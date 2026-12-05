// Checked Out page: the per-card Tags modal and the inline delete confirm in the Manage Tags modal.
// Row saves go through collection-groups.js's AJAX form handling, which must load first.

// A save that creates a new tag submits as a normal POST instead of over AJAX, so the page reloads and the
// new tag shows up in the Tag filter and in every card's Tags modal.
function handleTagFormSubmit(event) {
    const form = event.currentTarget;
    const newName = form.querySelector('#tagNewName');
    if (newName && newName.value.trim().length > 0) form.classList.remove('ajax-form');
}

function initCheckedOutPage() {
    document.getElementById('tagForm')?.addEventListener('submit', handleTagFormSubmit);
}

function openTagModal(btn) {
    const ds = btn.dataset;
    const form = document.getElementById('tagForm');
    if (!form) return;

    document.getElementById('tagPrintingID').value = ds.printingId;
    document.getElementById('tagCardName').textContent = ds.cardName || '';
    document.getElementById('tagNewName').value = '';

    const selected = new Set(parseTagIDs(ds.tagIds));
    form.querySelectorAll('input[name="tagIDs"]').forEach(checkbox => {
        checkbox.checked = selected.has(checkbox.value);
    });

    form.dataset.ajaxTarget = ds.rowId;
    form.classList.add('ajax-form');

    new bootstrap.Modal(document.getElementById('tagModal')).show();
}

function parseTagIDs(raw) {
    try {
        const ids = JSON.parse(raw || '[]');
        return Array.isArray(ids) ? ids.map(String) : [];
    } catch {
        return [];
    }
}

function toggleDeleteTagConfirm(btn, show) {
    const confirm = document.getElementById(btn.dataset.confirmTarget);
    if (confirm) confirm.hidden = !show;
}

initCheckedOutPage();
