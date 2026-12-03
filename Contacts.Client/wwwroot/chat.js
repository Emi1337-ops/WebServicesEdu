import { request } from "./api.js";

const get = id => document.getElementById(id);
const status = get("chat-status");
const onlineCount = get("online-count");
const messages = new Map();
let bufferedChanges;
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/chat")
    .withAutomaticReconnect()
    .build();

function announce(message, isError = false) {
    status.textContent = message;
    status.dataset.error = String(isError);
}

connection.on("OnlineCountChanged", count => { onlineCount.textContent = count; });
connection.on("MessageReceived", message => applyChange(() => messages.set(message.id, message)));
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

function renderMessages() {
    const list = get("public-messages");
    const atBottom = list.scrollHeight - list.scrollTop - list.clientHeight < 16;
    const items = [...messages.values()].sort((first, second) => first.id - second.id).map(message => {
        const item = document.createElement("li");
        const metadata = document.createElement("small");
        const time = document.createElement("time");
        time.dateTime = message.sentAtUtc;
        time.textContent = new Date(message.sentAtUtc).toLocaleString("ru-RU");
        metadata.append(message.senderName, time);
        const text = document.createElement("p");
        text.textContent = message.text;
        item.append(metadata, text);
        return item;
    });
    list.replaceChildren(...items);
    if (atBottom) list.scrollTop = list.scrollHeight;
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
    const session = await request("/api/chat/session");
    const headers = { "X-CSRF-TOKEN": session.token };
    get("account").hidden = false;
    get("guest-actions").hidden = Boolean(session.userId);
    get("member-actions").hidden = !session.userId;
    get("display-name").textContent = session.displayName;
    get("public-send").hidden = !session.userId;
    bindComposer(get("public-send"), "SendPublic", fields => [fields.text]);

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
