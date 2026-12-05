// Checked Out page: inline tag editing on each row (desktop), the Edit tags modal (phones), and the Manage Tags modal.
// Uses postAjax and buildTypeahead from site.js, and applyAjaxGroupResponse / updateTotalCountBadge from
// collection-groups.js, which must load first.

const MAX_TAG_SUGGESTIONS = 20;

// Adds a tag the server just applied to the page's known tags and the Tag filter, so every row suggests it at once.
function addKnownTag(tag) {
    if (!tag || !tag.id || !tag.name) return;
    const id = String(tag.id);

    const list = document.getElementById('checkoutTagList');
    if (list && !list.querySelector(`option[data-tag-id="${CSS.escape(id)}"]`)) {
        const option = document.createElement('option');
        option.value = tag.name;
        option.dataset.tagId = id;
        list.appendChild(option);
    }

    const filter = document.getElementById('filter-tag');
    if (filter && ![...filter.options].some(o => o.value === id)) {
        const option = new Option(tag.name, id);
        const after = [...filter.options].find(o => /^\d+$/.test(o.value) && o.text.localeCompare(tag.name, undefined, { sensitivity: 'base' }) > 0);
        filter.add(option, after ?? null);
    }
}

async function addCardTag(editor, rawName) {
    const name = (rawName || '').trim();
    if (!name) return;

    const input = editor.querySelector('.cc-tag-input');
    if (getCardTagNames(editor).some(n => n.toLowerCase() === name.toLowerCase())) {
        if (input) input.value = '';
        return;
    }

    if (input) input.disabled = true;
    await postTagChange(editor, 'AddCardTag', { tagName: name });
    if (input && input.isConnected) input.disabled = false;
}

function closeInlineTagInput(editor) {
    const wrap = editor.querySelector('[data-tag-input-wrap]');
    const input = editor.querySelector('.cc-tag-input');
    if (input) input.value = '';
    if (wrap) wrap.hidden = true;
    const addButton = editor.querySelector('[data-add-tag-button]');
    if (addButton) addButton.hidden = false;
}

function getCardTagNames(editor) {
    return [...editor.querySelectorAll('[data-tag-name]')].map(el => el.dataset.tagName);
}

function getKnownTagNames() {
    return [...document.querySelectorAll('#checkoutTagList option')].map(o => o.value);
}

// Existing tags containing the typed text (ignoring case) that the card doesn't already have, alphabetically.
function getTagSuggestions(editor, query) {
    const q = (query || '').trim().toLowerCase();
    if (!q) return [];

    const onCard = new Set(getCardTagNames(editor).map(n => n.toLowerCase()));
    return getKnownTagNames()
        .filter(name => !onCard.has(name.toLowerCase()) && name.toLowerCase().includes(q))
        .sort((a, b) => a.localeCompare(b, undefined, { sensitivity: 'base' }))
        .slice(0, MAX_TAG_SUGGESTIONS);
}

// A save that creates a new tag from the modal submits as a normal POST instead of over AJAX, so the page reloads
// and the new tag shows up in the Tag filter and the suggestions.
function handleTagFormSubmit(event) {
    const form = event.currentTarget;
    const newName = form.querySelector('#tagNewName');
    if (newName && newName.value.trim().length > 0) form.classList.remove('ajax-form');
}

function initCheckedOutPage() {
    document.getElementById('tagForm')?.addEventListener('submit', handleTagFormSubmit);

    const manageModal = document.getElementById('manageTagsModal');
    manageModal?.addEventListener('show.bs.modal', () => loadInto(document.getElementById('manageTagsBody')));
}

function initInlineTagInput(editor, input, menu) {
    // Registered before the typeahead's own keydown so it can tell whether Escape is closing the suggestions.
    input.addEventListener('keydown', e => {
        if (e.key !== 'Escape') return;
        const suggestionsOpen = menu.style.display === 'block';
        if (suggestionsOpen) return;
        if (input.value) input.value = '';
        else closeInlineTagInput(editor);
    });

    const typeahead = buildTypeahead(
        input,
        menu,
        name => addCardTag(editor, name),
        () => addCardTag(editor, input.value));

    input.addEventListener('input', () => typeahead.show(getTagSuggestions(editor, input.value)));
    input.addEventListener('blur', () => setTimeout(() => {
        if (input.isConnected && !input.disabled && !input.value.trim()) closeInlineTagInput(editor);
    }, 200));

    input.dataset.ready = 'true';
}

// Replaces the container's contents with the HTML at its data-url; returns false if the load failed.
async function loadInto(container) {
    if (!container) return false;

    try {
        const response = await fetch(container.dataset.url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
        if (!response.ok) throw new Error(`HTTP ${response.status}`);
        container.innerHTML = await response.text();
        return true;
    } catch (err) {
        console.error('Loading tags failed', err);
        container.innerHTML = '<p class="text-danger mb-0">Couldn&rsquo;t load tags. Close this and try again.</p>';
        return false;
    }
}

function openInlineTagInput(btn) {
    const editor = btn.closest('.cc-tag-editor');
    if (!editor) return;

    const wrap = editor.querySelector('[data-tag-input-wrap]');
    const input = editor.querySelector('.cc-tag-input');
    const menu = wrap?.querySelector('.cc-typeahead-menu');
    if (!wrap || !input || !menu) return;

    if (!input.dataset.ready) initInlineTagInput(editor, input, menu);

    btn.hidden = true;
    wrap.hidden = false;
    input.focus();
}

async function openTagModal(btn) {
    const ds = btn.dataset;
    const form = document.getElementById('tagForm');
    if (!form) return;

    document.getElementById('tagPrintingID').value = ds.printingId;
    document.getElementById('tagCardName').textContent = ds.cardName || '';
    document.getElementById('tagNewName').value = '';
    form.dataset.ajaxTarget = ds.rowId;
    form.classList.add('ajax-form');

    new bootstrap.Modal(document.getElementById('tagModal')).show();

    const choices = document.getElementById('tagChoices');
    if (!(await loadInto(choices))) return;

    const selected = new Set(parseTagIDs(ds.tagIds));
    choices.querySelectorAll('input[name="tagIDs"]').forEach(checkbox => {
        checkbox.checked = selected.has(checkbox.value);
    });
}

function parseTagIDs(raw) {
    try {
        const ids = JSON.parse(raw || '[]');
        return Array.isArray(ids) ? ids.map(String) : [];
    } catch {
        return [];
    }
}

function parseAddedTagHeader(raw) {
    if (!raw) return null;
    try {
        return JSON.parse(decodeURIComponent(raw));
    } catch {
        return null;
    }
}

// Posts one inline tag change for the editor's card and swaps in the re-rendered row (or drops it if it no longer
// matches the filters), the same way the row's other AJAX actions do.
async function postTagChange(editor, handler, fields) {
    const formData = new FormData(editor);
    Object.entries(fields).forEach(([key, value]) => formData.append(key, value));
    const url = `/CheckedOut?handler=${handler}&${editor.dataset.filterParams || ''}`;

    try {
        const response = await postAjax(url, formData);
        if (!response.ok) {
            alert('Something went wrong saving that tag. Please refresh and try again.');
            return;
        }

        addKnownTag(parseAddedTagHeader(response.headers.get('X-Checkout-Tag')));
        const totalCount = response.headers.get('X-Total-Count');
        if (totalCount !== null) updateTotalCountBadge(Number(totalCount));
        applyAjaxGroupResponse(editor, await response.text());
    } catch (err) {
        console.error('Saving a tag failed', err);
        alert('Something went wrong saving that tag. Please refresh and try again.');
    }
}

async function removeCardTag(btn) {
    const editor = btn.closest('.cc-tag-editor');
    if (!editor) return;

    btn.disabled = true;
    await postTagChange(editor, 'RemoveCardTag', { tagID: btn.dataset.tagId });
    if (btn.isConnected) btn.disabled = false;
}

function toggleDeleteTagConfirm(btn, show) {
    const confirm = document.getElementById(btn.dataset.confirmTarget);
    if (confirm) confirm.hidden = !show;
}

initCheckedOutPage();
