// Fenêtre de l'assistant. Le navigateur parle seulement à ChatController :
// la clé Azure OpenAI reste sur le serveur.
(function () {
    const chat = document.getElementById("chat");
    const toggle = document.getElementById("chat-toggle");
    const form = document.getElementById("chat-form");
    const input = document.getElementById("chat-input");
    const messages = document.getElementById("chat-messages");
    const conversations = document.getElementById("chat-conversations");

    function open(isOpen) {
        chat.hidden = !isOpen;
        toggle.setAttribute("aria-expanded", isOpen);
        if (isOpen) {
            (input && !input.disabled ? input : document.getElementById("chat-close")).focus();
        } else {
            toggle.focus();
        }
    }

    toggle.addEventListener("click", function () { open(chat.hidden); });
    document.getElementById("chat-close").addEventListener("click", function () { open(false); });
    chat.addEventListener("keydown", function (event) {
        if (event.key === "Escape") { open(false); }
    });

    // Un visiteur voit seulement l'invitation à se connecter.
    if (!form) { return; }

    const welcome = messages.innerHTML;
    let conversationId = null;

    // ---------- Échanges avec le serveur ----------

    async function callServer(url, data) {
        // Cet en-tête demande un code 401 au lieu d'une redirection si la session a expiré.
        const options = { headers: { "X-Requested-With": "XMLHttpRequest" } };
        if (data) {
            // new FormData(form) contient aussi le jeton antiforgery du formulaire.
            options.method = "POST";
            options.body = data;
        }

        let response;
        try {
            response = await fetch(url, options);
        } catch {
            throw new Error("Connexion au site impossible. Vérifiez votre réseau.");
        }
        if (response.ok) { return response.json(); }
        if (response.status === 401) { throw new Error("Votre session a expiré. Reconnectez-vous."); }
        if (response.status === 429) { throw new Error("Trop de questions en peu de temps. Patientez une minute."); }

        const details = await response.json().catch(function () { return {}; });
        throw new Error(details.error || "Une erreur est survenue. Réessayez.");
    }

    // ---------- Affichage ----------

    // textContent affiche le texte tel quel : du HTML reçu n'est jamais exécuté.
    function createElement(tag, className, text) {
        const element = document.createElement(tag);
        element.className = className;
        if (text) { element.textContent = text; }
        return element;
    }

    function add(element) {
        messages.append(element);
        messages.scrollTop = messages.scrollHeight;
        return element;
    }

    function showMessage(message) {
        add(createElement("p", message.isAssistant ? "chat-bubble" : "chat-bubble chat-mine", message.text));
        message.products.forEach(function (product) {
            const link = createElement("a", "chat-product");
            link.href = chat.dataset.productUrl + "/" + product.productId;
            const image = createElement("img", "thumb");
            image.src = product.imageUrl || "/images/placeholder.svg";
            image.alt = "";
            const text = createElement("span", "");
            text.append(createElement("strong", "", product.name),
                createElement("span", "", product.price + (product.isInStock ? "" : " (en rupture)")));
            link.append(image, text);
            add(link);
        });
    }

    function showError(error) {
        add(createElement("p", "chat-notice", error.message));
    }

    function showConversation() {
        conversations.hidden = true;
        messages.hidden = false;
        form.hidden = false;
    }

    // ---------- Actions ----------

    form.addEventListener("submit", async function (event) {
        event.preventDefault();
        const text = input.value.trim();
        if (!text) { return; }

        const data = new FormData(form);
        if (conversationId) { data.append("ConversationId", conversationId); }

        showMessage({ isAssistant: false, text: text, products: [] });
        const waiting = add(createElement("p", "chat-bubble chat-waiting", "L'assistant écrit…"));
        const button = form.querySelector("button");
        button.disabled = true;
        input.value = "";
        try {
            const reply = await callServer(chat.dataset.sendUrl, data);
            conversationId = reply.conversationId;
            waiting.remove();
            showMessage(reply.message);
        } catch (error) {
            waiting.remove();
            showError(error);
            input.value = input.value || text;
        }
        button.disabled = false;
        input.focus();
    });

    document.getElementById("chat-new").addEventListener("click", function () {
        conversationId = null;
        messages.innerHTML = welcome;
        showConversation();
        input.focus();
    });

    document.getElementById("chat-history").addEventListener("click", async function () {
        if (!conversations.hidden) { showConversation(); return; }
        try {
            const list = await callServer(chat.dataset.historyUrl);
            conversations.replaceChildren(...list.map(createConversationRow));
            if (list.length === 0) {
                conversations.append(createElement("li", "text-secondary", "Aucune conversation enregistrée."));
            }
            messages.hidden = true;
            form.hidden = true;
            conversations.hidden = false;
        } catch (error) {
            showError(error);
        }
    });

    function createConversationRow(conversation) {
        const row = createElement("li", "chat-conversation");

        const openButton = createElement("button", "chat-open");
        openButton.type = "button";
        openButton.append(createElement("strong", "", conversation.title), createElement("small", "", conversation.date));
        openButton.addEventListener("click", async function () {
            showConversation();
            try {
                const list = await callServer(chat.dataset.messagesUrl + "/" + conversation.conversationId);
                conversationId = conversation.conversationId;
                messages.replaceChildren();
                list.forEach(showMessage);
            } catch (error) {
                showError(error);
            }
        });

        const deleteButton = createElement("button", "chat-delete");
        deleteButton.type = "button";
        deleteButton.setAttribute("aria-label", "Supprimer la conversation : " + conversation.title);
        deleteButton.append(createElement("i", "bi bi-trash"));
        deleteButton.addEventListener("click", async function () {
            if (!window.confirm("Supprimer cette conversation ?")) { return; }
            try {
                await callServer(chat.dataset.deleteUrl + "/" + conversation.conversationId, new FormData(form));
                row.remove();
                if (conversationId === conversation.conversationId) {
                    conversationId = null;
                    messages.innerHTML = welcome;
                }
            } catch (error) {
                showConversation();
                showError(error);
            }
        });

        row.append(openButton, deleteButton);
        return row;
    }
})();
