import { request } from "./api.js";

const get = id => document.getElementById(id);
const status = get("chat-status");
const onlineCount = get("online-count");
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/chat")
    .withAutomaticReconnect()
    .build();

function announce(message, isError = false) {
    status.textContent = message;
    status.dataset.error = String(isError);
}

connection.on("OnlineCountChanged", count => { onlineCount.textContent = count; });
connection.onreconnecting(() => {
    onlineCount.textContent = "—";
    announce("Переподключение к чату…");
});
connection.onreconnected(() => announce(""));
connection.onclose(() => {
    onlineCount.textContent = "—";
    announce("Связь потеряна. Обновите страницу для подключения.", true);
});

async function start() {
    const session = await request("/api/chat/session");
    const headers = { "X-CSRF-TOKEN": session.token };
    get("account").hidden = false;
    get("guest-actions").hidden = Boolean(session.userId);
    get("member-actions").hidden = !session.userId;
    get("display-name").textContent = session.displayName;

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
}

start().catch(error => announce(error.message, true));
