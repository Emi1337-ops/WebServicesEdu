import { request } from "./api.js";

const get = id => document.getElementById(id);
const status = get("chat-status");
const onlineCount = get("online-count");
const recipients = get("private-send").elements.namedItem("recipientId");
const messages = new Map();
let bufferedChanges;
let session;
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/chat")
    .withAutomaticReconnect()
    .build();

function announce(message, isError = false) {
    status.textContent = message;
    status.dataset.error = String(isError);
}

connection.on("OnlineCountChanged", count => { onlineCount.textContent = count; });
connection.on("OnlineUsersChanged", users => {
    const selected = recipients.value;
    const available = users.filter(user => user.id !== session.userId);
    recipients.replaceChildren(recipients.options[0], ...available.map(user => new Option(user.name, user.id)));
    recipients.value = available.some(user => user.id === selected) ? selected : "";
});
connection.on("MessageReceived", message => applyChange(() => messages.set(message.id, message)));
connection.on("MessageDeleted", id => applyChange(() => messages.delete(id)));
connection.onreconnecting(() => {
    onlineCount.textContent = "—";
    announce("Переподключение к чату…");
});
connection.onreconnected(() => {
    announce("");
    loadMessages().catch(error => announce(error.message, true));
});
connection.onclose(() => {
    onlineCount.textContent = "—";
    announce("Связь потеряна. Обновите страницу для подключения.", true);
});

function renderList(list, entries) {
    const atBottom = list.scrollHeight - list.scrollTop - list.clientHeight < 16;
    const items = entries.map(message => {
        const item = document.createElement("li");
        const metadata = document.createElement("small");
        const time = document.createElement("time");
        time.dateTime = message.sentAtUtc;
        time.textContent = new Date(message.sentAtUtc).toLocaleString("ru-RU");
        const participants = message.recipientName
            ? `${message.senderName} · ${message.recipientName}`
            : message.senderName;
        metadata.append(participants, time);
        const text = document.createElement("p");
        text.textContent = message.text;
        item.append(metadata, text);
        if (session?.isAdministrator) {
            const remove = document.createElement("button");
            remove.type = "button";
            remove.className = "secondary remove-message";
            remove.textContent = "Удалить";
            remove.addEventListener("click", async () => {
                if (!window.confirm("Удалить сообщение?")) return;
                try {
                    await connection.invoke("DeleteMessage", message.id);
                    announce("");
                } catch (error) {
                    announce(error.message, true);
                }
            });
            item.append(remove);
        }
        return item;
    });
    list.replaceChildren(...items);
    if (atBottom) list.scrollTop = list.scrollHeight;
}

function renderMessages() {
    const ordered = [...messages.values()].sort((first, second) => first.id - second.id);
    renderList(get("public-messages"), ordered.filter(message => !message.recipientId));
    if (session?.userId) {
        renderList(get("private-messages"), ordered.filter(message => message.recipientId));
    }
}

function applyChange(change) {
    if (bufferedChanges) {
        bufferedChanges.push(change);
    } else {
        change();
        renderMessages();
    }
}

async function loadMessages() {
    if (bufferedChanges) return;
    bufferedChanges = [];
    try {
        const history = await request("/api/chat/messages");
        messages.clear();
        for (const message of history) messages.set(message.id, message);
    } finally {
        const pending = bufferedChanges;
        bufferedChanges = undefined;
        for (const change of pending) change();
        renderMessages();
    }
}

function bindComposer(form, method, getArguments) {
    form.addEventListener("submit", async event => {
        event.preventDefault();
        const submit = form.querySelector('[type="submit"]');
        submit.disabled = true;
        try {
            const fields = Object.fromEntries(new FormData(form));
            await connection.invoke(method, ...getArguments(fields));
            form.elements.namedItem("text").value = "";
            announce("");
        } catch (error) {
            announce(error.message, true);
        } finally {
            submit.disabled = false;
        }
    });
}

async function start() {
    session = await request("/api/chat/session");
    const headers = { "X-CSRF-TOKEN": session.token };
    get("account").hidden = false;
    get("guest-actions").hidden = Boolean(session.userId);
    get("member-actions").hidden = !session.userId;
    get("display-name").textContent = session.displayName;
    get("public-send").hidden = !session.userId;
    get("private-panel").hidden = !session.userId;
    bindComposer(get("public-send"), "SendPublic", fields => [fields.text]);
    bindComposer(get("private-send"), "SendPrivate", fields => [fields.recipientId, fields.text]);

    for (const button of document.querySelectorAll("[data-account-form]")) {
        button.addEventListener("click", () => {
            for (const formId of ["login", "register"]) {
                get(formId).hidden = formId !== button.dataset.accountForm;
            }
        });
    }

    async function updateSession(action, data) {
        try {
            await request(`/api/chat/session/${action}`, "POST", data, headers);
            window.location.reload();
        } catch (error) {
            announce(error.message, true);
        }
    }

    for (const formId of ["login", "register"]) {
        get(formId).addEventListener("submit", event => {
            event.preventDefault();
            updateSession(formId, Object.fromEntries(new FormData(event.currentTarget)));
        });
    }
    get("logout").addEventListener("click", () => updateSession("logout"));

    await connection.start();
    await loadMessages();
}

start().catch(error => announce(error.message, true));
