import { afterEach, describe, expect, it, vi } from 'vitest';
import { loadScript } from './loadScript.js';

const PAGE_HTML = `
  <div id="checkedout-row-101">
    <button id="editTags" type="button"
            data-row-id="checkedout-row-101"
            data-printing-id="101"
            data-card-name="Synthetic Card"
            data-tag-ids="[7]">Edit tags</button>
  </div>
  <div class="modal" id="tagModal">
    <form id="tagForm" class="ajax-form" action="/CheckedOut?handler=SetTags">
      <input type="hidden" name="printingID" id="tagPrintingID" />
      <span id="tagCardName"></span>
      <input type="checkbox" name="tagIDs" value="7" />
      <input type="checkbox" name="tagIDs" value="8" checked />
      <input type="text" id="tagNewName" name="newTagName" value="leftover" />
    </form>
  </div>
  <button id="showConfirm" type="button" data-confirm-target="delete-tag-confirm-7">Delete</button>
  <form id="delete-tag-confirm-7" hidden></form>`;

function setUpPage() {
  document.body.innerHTML = PAGE_HTML;
  loadScript('checked-out.js');
}

function submitTagForm() {
  const form = document.getElementById('tagForm');
  form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
  return form;
}

describe('checked-out.js', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
  });

  describe('openTagModal', () => {
    it('fills the modal from the row and checks only that card\'s tags', () => {
      setUpPage();

      openTagModal(document.getElementById('editTags'));

      expect(document.getElementById('tagPrintingID').value).toBe('101');
      expect(document.getElementById('tagCardName').textContent).toBe('Synthetic Card');
      expect(document.getElementById('tagNewName').value).toBe('');
      const checked = [...document.querySelectorAll('input[name="tagIDs"]')].filter(c => c.checked).map(c => c.value);
      expect(checked).toEqual(['7']);
    });

    it('targets the row for the AJAX swap and shows the modal', () => {
      setUpPage();

      openTagModal(document.getElementById('editTags'));

      const form = document.getElementById('tagForm');
      expect(form.dataset.ajaxTarget).toBe('checkedout-row-101');
      expect(form.classList.contains('ajax-form')).toBe(true);
      expect(globalThis.bootstrap.Modal).toHaveBeenCalledWith(document.getElementById('tagModal'));
    });

    it('restores AJAX saving after an earlier submit switched it off', () => {
      setUpPage();
      document.getElementById('tagForm').classList.remove('ajax-form');

      openTagModal(document.getElementById('editTags'));

      expect(document.getElementById('tagForm').classList.contains('ajax-form')).toBe(true);
    });
  });

  describe('parseTagIDs', () => {
    it.each([
      ['[7,8]', ['7', '8']],
      ['', []],
      ['not json', []],
      ['{"id":7}', []]
    ])('parses %s', (raw, expected) => {
      setUpPage();

      expect(parseTagIDs(raw)).toEqual(expected);
    });
  });

  describe('tag form submit', () => {
    it('a new tag name submits as a normal post so the page reloads', () => {
      setUpPage();
      document.getElementById('tagNewName').value = 'Snake-Eye';

      const form = submitTagForm();

      expect(form.classList.contains('ajax-form')).toBe(false);
    });

    it('a blank new tag name keeps the AJAX save', () => {
      setUpPage();
      document.getElementById('tagNewName').value = '   ';

      const form = submitTagForm();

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
