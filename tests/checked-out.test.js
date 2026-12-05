import { afterEach, describe, expect, it, vi } from 'vitest';
import { loadScript } from './loadScript.js';

const ROW_HTML = `
  <div class="list-group">
    <div id="checkedout-row-101">
      <form class="cc-tag-editor" data-ajax-target="checkedout-row-101" data-filter-params="tag=untagged&pageNumber=1">
        <input type="hidden" name="__RequestVerificationToken" value="token" />
        <input type="hidden" name="printingID" value="101" />
        <span data-tag-id="7" data-tag-name="Staples">Staples
          <button type="button" id="removeStaples" data-tag-id="7">&times;</button>
        </span>
        <button type="button" id="addTag" data-add-tag-button>+ Add tag</button>
        <span data-tag-input-wrap hidden>
          <input type="text" class="cc-tag-input" />
          <span class="cc-typeahead-menu"></span>
        </span>
        <button type="button" id="editTags"
                data-row-id="checkedout-row-101"
                data-printing-id="101"
                data-card-name="Synthetic Card"
                data-tag-ids="[7]">Edit tags</button>
      </form>
    </div>
  </div>`;

const PAGE_HTML = `
  ${ROW_HTML}
  <select id="filter-tag">
    <option value="">Any</option>
    <option value="untagged">Untagged</option>
    <option value="9">Branded</option>
    <option value="7">Staples</option>
  </select>
  <datalist id="checkoutTagList">
    <option value="Branded" data-tag-id="9"></option>
    <option value="Staples" data-tag-id="7"></option>
    <option value="Snake-Eye" data-tag-id="8"></option>
  </datalist>
  <div class="modal" id="tagModal">
    <form id="tagForm" class="ajax-form" action="/CheckedOut?handler=SetTags">
      <input type="hidden" name="printingID" id="tagPrintingID" />
      <span id="tagCardName"></span>
      <div id="tagChoices" data-url="/CheckedOut?handler=TagChoices"></div>
      <input type="text" id="tagNewName" name="newTagName" value="leftover" />
    </form>
  </div>
  <div class="modal" id="manageTagsModal">
    <div id="manageTagsBody" data-url="/CheckedOut?handler=ManageTags&tag="></div>
  </div>
  <button id="showConfirm" type="button" data-confirm-target="delete-tag-confirm-7">Delete</button>
  <form id="delete-tag-confirm-7" hidden></form>`;

function fakeResponse(html, headers = {}, ok = true) {
  return {
    ok,
    status: ok ? 200 : 400,
    headers: { get: (name) => headers[name] ?? null },
    text: async () => html
  };
}

function setUpPage() {
  document.body.innerHTML = PAGE_HTML;
  loadScript('site.js');
  loadScript('collection-groups.js');
  loadScript('checked-out.js');
}

function editor() {
  return document.querySelector('.cc-tag-editor');
}

function tagInput() {
  return document.querySelector('.cc-tag-input');
}

function type(value) {
  const input = tagInput();
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

function press(key) {
  tagInput().dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
}

function postedFields() {
  const [url, body] = globalThis.postAjax.mock.calls[0];
  return { url, fields: Object.fromEntries(body.entries()) };
}

describe('checked-out.js', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  describe('getTagSuggestions', () => {
    it('matches text anywhere in the name, ignoring case, and leaves out the card\'s own tags', () => {
      setUpPage();

      // Every known tag contains an "a", but Staples is already on the card.
      expect(getTagSuggestions(editor(), 'A')).toEqual(['Branded', 'Snake-Eye']);
      expect(getTagSuggestions(editor(), 'and')).toEqual(['Branded']);
    });

    it('suggests nothing until something is typed', () => {
      setUpPage();

      expect(getTagSuggestions(editor(), '   ')).toEqual([]);
    });
  });

  describe('inline Add tag', () => {
    it('opening shows and focuses the input in place of the button', () => {
      setUpPage();

      openInlineTagInput(document.getElementById('addTag'));

      expect(document.querySelector('[data-tag-input-wrap]').hidden).toBe(false);
      expect(document.getElementById('addTag').hidden).toBe(true);
      expect(document.activeElement).toBe(tagInput());
    });

    it('typing shows matching suggestions', () => {
      setUpPage();
      openInlineTagInput(document.getElementById('addTag'));

      type('snake');

      const items = [...document.querySelectorAll('.cc-typeahead-menu [data-ti]')].map(i => i.textContent);
      expect(items).toEqual(['Snake-Eye']);
    });

    it('Enter without a highlighted suggestion adds exactly what was typed', async () => {
      setUpPage();
      globalThis.postAjax = vi.fn().mockResolvedValue(fakeResponse('<div id="checkedout-row-101">new</div>'));
      openInlineTagInput(document.getElementById('addTag'));
      type('Hand Traps');

      press('Enter');
      await vi.waitFor(() => expect(globalThis.postAjax).toHaveBeenCalled());

      const { url, fields } = postedFields();
      expect(url).toBe('/CheckedOut?handler=AddCardTag&tag=untagged&pageNumber=1');
      expect(fields.tagName).toBe('Hand Traps');
      expect(fields.printingID).toBe('101');
      expect(fields.__RequestVerificationToken).toBe('token');
    });

    it('arrowing to a suggestion and pressing Enter adds that tag', async () => {
      setUpPage();
      globalThis.postAjax = vi.fn().mockResolvedValue(fakeResponse(''));
      openInlineTagInput(document.getElementById('addTag'));
      type('snake');

      press('ArrowDown');
      press('Enter');
      await vi.waitFor(() => expect(globalThis.postAjax).toHaveBeenCalled());

      expect(postedFields().fields.tagName).toBe('Snake-Eye');
    });

    it('a tag the card already has is not posted again', async () => {
      setUpPage();
      globalThis.postAjax = vi.fn();

      await addCardTag(editor(), ' staples ');

      expect(globalThis.postAjax).not.toHaveBeenCalled();
      expect(tagInput().value).toBe('');
    });

    it('a successful add swaps in the new row and offers a newly created tag everywhere', async () => {
      setUpPage();
      const header = encodeURIComponent(JSON.stringify({ id: 12, name: 'Hand Traps' }));
      globalThis.postAjax = vi.fn().mockResolvedValue(fakeResponse('<div id="checkedout-row-101">updated</div>', { 'X-Checkout-Tag': header }));

      await addCardTag(editor(), 'Hand Traps');

      expect(document.getElementById('checkedout-row-101').textContent).toBe('updated');
      expect(document.querySelector('#checkoutTagList option[data-tag-id="12"]').value).toBe('Hand Traps');
      const filterOptions = [...document.getElementById('filter-tag').options].map(o => o.text);
      expect(filterOptions).toEqual(['Any', 'Untagged', 'Branded', 'Hand Traps', 'Staples']);
    });

    it('a failed add alerts and leaves the row alone', async () => {
      setUpPage();
      globalThis.postAjax = vi.fn().mockResolvedValue(fakeResponse('', {}, false));
      const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});

      await addCardTag(editor(), 'Hand Traps');

      expect(alertSpy).toHaveBeenCalledTimes(1);
      expect(document.getElementById('checkedout-row-101')).not.toBeNull();
      expect(tagInput().disabled).toBe(false);
    });

    it('Escape with suggestions closed clears typed text first, then closes the input', () => {
      setUpPage();
      openInlineTagInput(document.getElementById('addTag'));
      tagInput().value = 'Hand';

      press('Escape');
      expect(tagInput().value).toBe('');
      expect(document.querySelector('[data-tag-input-wrap]').hidden).toBe(false);

      press('Escape');
      expect(document.querySelector('[data-tag-input-wrap]').hidden).toBe(true);
      expect(document.getElementById('addTag').hidden).toBe(false);
    });

    it('Escape with suggestions open only closes the suggestions', () => {
      setUpPage();
      openInlineTagInput(document.getElementById('addTag'));
      type('snake');

      press('Escape');

      expect(document.querySelector('.cc-typeahead-menu').style.display).toBe('none');
      expect(tagInput().value).toBe('snake');
      expect(document.querySelector('[data-tag-input-wrap]').hidden).toBe(false);
    });
  });

  describe('removeCardTag', () => {
    it('posts the tag to remove for the row\'s card', async () => {
      setUpPage();
      globalThis.postAjax = vi.fn().mockResolvedValue(fakeResponse('<div id="checkedout-row-101">updated</div>'));

      await removeCardTag(document.getElementById('removeStaples'));

      const { url, fields } = postedFields();
      expect(url).toBe('/CheckedOut?handler=RemoveCardTag&tag=untagged&pageNumber=1');
      expect(fields.tagID).toBe('7');
      expect(fields.printingID).toBe('101');
    });
  });

  describe('addKnownTag', () => {
    it('ignores a tag the page already knows', () => {
      setUpPage();

      addKnownTag({ id: 7, name: 'Staples' });

      expect(document.querySelectorAll('#checkoutTagList option').length).toBe(3);
      expect(document.getElementById('filter-tag').options.length).toBe(4);
    });

    it('appends a tag that sorts last to the end of the filter', () => {
      setUpPage();

      addKnownTag({ id: 13, name: 'Zombies' });

      const filter = document.getElementById('filter-tag');
      expect(filter.options[filter.options.length - 1].text).toBe('Zombies');
    });
  });

  describe('parseAddedTagHeader', () => {
    it.each([
      [null, null],
      ['%E0%A4%A', null],
      [encodeURIComponent('{"id":1,"name":"Staples"}'), { id: 1, name: 'Staples' }]
    ])('parses %s', (raw, expected) => {
      setUpPage();

      expect(parseAddedTagHeader(raw)).toEqual(expected);
    });
  });

  describe('openTagModal', () => {
    it('fills the modal, loads the current tags, and checks only that card\'s tags', async () => {
      setUpPage();
      const fetchMock = vi.fn().mockResolvedValue(fakeResponse(
        '<input type="checkbox" name="tagIDs" value="7" /><input type="checkbox" name="tagIDs" value="8" checked />'));
      vi.stubGlobal('fetch', fetchMock);

      await openTagModal(document.getElementById('editTags'));

      expect(fetchMock).toHaveBeenCalledWith('/CheckedOut?handler=TagChoices', expect.anything());
      expect(document.getElementById('tagPrintingID').value).toBe('101');
      expect(document.getElementById('tagCardName').textContent).toBe('Synthetic Card');
      expect(document.getElementById('tagNewName').value).toBe('');
      const checked = [...document.querySelectorAll('#tagChoices input')].filter(c => c.checked).map(c => c.value);
      expect(checked).toEqual(['7']);
      const form = document.getElementById('tagForm');
      expect(form.dataset.ajaxTarget).toBe('checkedout-row-101');
      expect(form.classList.contains('ajax-form')).toBe(true);
    });

    it('shows an error in the modal when the tags can\'t be loaded', async () => {
      setUpPage();
      vi.stubGlobal('fetch', vi.fn().mockResolvedValue(fakeResponse('', {}, false)));
      vi.spyOn(console, 'error').mockImplementation(() => {});

      await openTagModal(document.getElementById('editTags'));

      expect(document.getElementById('tagChoices').textContent).toContain('load tags');
    });
  });

  describe('Manage Tags modal', () => {
    it('loads the current tag list each time it opens', async () => {
      setUpPage();
      const fetchMock = vi.fn().mockResolvedValue(fakeResponse('<ul>tags</ul>'));
      vi.stubGlobal('fetch', fetchMock);

      document.getElementById('manageTagsModal').dispatchEvent(new Event('show.bs.modal'));

      await vi.waitFor(() => expect(document.getElementById('manageTagsBody').innerHTML).toBe('<ul>tags</ul>'));
      expect(fetchMock).toHaveBeenCalledWith('/CheckedOut?handler=ManageTags&tag=', expect.anything());
    });
  });

  describe('tag modal submit', () => {
    it('a new tag name submits as a normal post so the page reloads', () => {
      setUpPage();
      document.getElementById('tagNewName').value = 'Snake-Eye';
      const form = document.getElementById('tagForm');

      form.dispatchEvent(new Event('submit', { bubbles: false, cancelable: true }));

      expect(form.classList.contains('ajax-form')).toBe(false);
    });

    it('a blank new tag name keeps the AJAX save', () => {
      setUpPage();
      document.getElementById('tagNewName').value = '   ';
      const form = document.getElementById('tagForm');

      form.dispatchEvent(new Event('submit', { bubbles: false, cancelable: true }));

      expect(form.classList.contains('ajax-form')).toBe(true);
    });
  });

  describe('toggleDeleteTagConfirm', () => {
    it('shows and hides the inline confirm', () => {
      setUpPage();
      const button = document.getElementById('showConfirm');
      const confirm = document.getElementById('delete-tag-confirm-7');

      toggleDeleteTagConfirm(button, true);
      expect(confirm.hidden).toBe(false);

      toggleDeleteTagConfirm(button, false);
      expect(confirm.hidden).toBe(true);
    });
  });
});
