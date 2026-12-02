import { request } from "./api.js";

function mountDirectory(section, endpoint, columns, singular, afterChange = async () => {}) {
    const filter = section.querySelector(".filter");
    const editor = section.querySelector(".editor");
    const table = section.querySelector("tbody");
    const status = section.querySelector(".status");
    let editingId = null;
    let loadNumber = 0;

    function announce(message, isError = false) {
        status.textContent = message;
        status.dataset.error = String(isError);
    }

    async function run(action) {
        try {
            await action();
        } catch (error) {
            announce(error.message, true);
        }
    }

    async function load() {
        const params = new URLSearchParams();
        for (const [key, value] of new FormData(filter)) {
            if (value) params.set(key, value);
        }
        const currentLoad = ++loadNumber;
        const items = await request(`${endpoint}?${params}`);
        if (currentLoad !== loadNumber) return;

        table.replaceChildren();
        for (const item of items) {
            const row = table.insertRow();
            for (const key of columns) row.insertCell().textContent = item[key];
            const actions = row.insertCell();
            actions.className = "actions";
            const edit = document.createElement("button");
            edit.type = "button";
            edit.className = "secondary";
            edit.textContent = "Изменить";
            edit.addEventListener("click", () => openEditor(item));
            const remove = document.createElement("button");
            remove.type = "button";
            remove.className = "danger";
            remove.textContent = "Удалить";
            remove.addEventListener("click", () => run(async () => {
                if (!window.confirm(`Удалить ${singular} «${item.name}»?`)) return;
                await request(`${endpoint}/${item.id}`, "DELETE");
                if (editingId === item.id) closeEditor();
                await afterChange();
                await load();
            }));
            actions.append(edit, remove);
        }
        announce(items.length ? "" : "По этому запросу ничего не найдено.");
    }

    function openEditor(item) {
        editor.reset();
        editingId = item?.id ?? null;
        for (const [key] of new FormData(editor)) {
            editor.elements.namedItem(key).value = item?.[key] ?? "";
        }
        editor.hidden = false;
        editor.elements.namedItem("name").focus();
    }

    function closeEditor() {
        editor.hidden = true;
        editingId = null;
    }

    section.querySelector(".add").addEventListener("click", () => openEditor());
    section.querySelector(".cancel").addEventListener("click", closeEditor);
    filter.addEventListener("submit", event => {
        event.preventDefault();
        run(load);
    });
    editor.addEventListener("submit", event => {
        event.preventDefault();
        const data = Object.fromEntries(new FormData(editor));
        if ("groupId" in data) data.groupId = Number(data.groupId);
        const submit = editor.querySelector('[type="submit"]');
        submit.disabled = true;
        run(async () => {
            try {
                const url = editingId === null ? endpoint : `${endpoint}/${editingId}`;
                await request(url, editingId === null ? "POST" : "PUT", data);
                closeEditor();
                await afterChange();
                await load();
            } finally {
                submit.disabled = false;
            }
        });
    });

    return () => run(load);
}

const contacts = document.querySelector("#contacts");
const loadContacts = mountDirectory(contacts, "/api/contacts", ["name", "phone", "groupName"], "контакт");
const loadGroups = mountDirectory(document.querySelector("#groups"), "/api/groups", ["name"], "группу", async () => {
    await refreshGroupOptions();
    await loadContacts();
});

async function refreshGroupOptions() {
    const groups = await request("/api/groups");
    for (const select of contacts.querySelectorAll('select[name="groupId"]')) {
        const selected = select.value;
        select.replaceChildren(select.options[0], ...groups.map(group => new Option(group.name, group.id)));
        select.value = groups.some(group => String(group.id) === selected) ? selected : "";
    }
}

loadGroups();
loadContacts();
refreshGroupOptions().catch(error => {
    const status = contacts.querySelector(".status");
    status.textContent = error.message;
    status.dataset.error = "true";
});
