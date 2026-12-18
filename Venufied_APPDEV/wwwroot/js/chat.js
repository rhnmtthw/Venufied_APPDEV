(() => {
  const widget = document.querySelector("[data-chat]");
  if (!widget) return;
  const dialog = widget.querySelector("[data-chat-dialog]");
  const opener = widget.querySelector("[data-chat-open]");
  const messages = widget.querySelector("[data-chat-messages]");
  const form = widget.querySelector("[data-chat-form]");
  const input = form.elements.message;
  const typing = widget.querySelector("[data-chat-typing]");

  const formatBotReply = text => text
    .replace(/\r\n?/g, "\n")
    .replace(/[ \t]*•[ \t]*/g, "\n• ")
    .replace(/\n{3,}/g, "\n\n")
    .trim();

  // Restore the signed-in user's saved conversation so a page change does not wipe the panel.
  const historyUrl = widget.dataset.chatHistoryUrl;
  if (historyUrl) {
    fetch(historyUrl, { headers: { Accept: "application/json" } })
      .then(response => (response.ok ? response.json() : { messages: [] }))
      .then(result => {
        const saved = result.messages || [];
        if (!saved.length || messages.querySelector(".v-chat__bubble--user")) return;
        saved.forEach(item => {
          const message = document.createElement("p");
          message.className = "v-chat__bubble v-chat__bubble--" + (item.role === "user" ? "user" : "bot");
          message.textContent = item.role === "user" ? item.text : formatBotReply(item.text);
          messages.insertBefore(message, typing);
        });
        scrollToLatest();
      })
      .catch(() => {});
  }

  opener.addEventListener("click", () => { dialog.showModal(); input.focus(); scrollToLatest(); });
  widget.querySelector("[data-chat-close]").addEventListener("click", () => dialog.close());
  dialog.addEventListener("close", () => opener.focus());

  // Keep the newest message in view: scroll now and again after layout settles.
  const scrollToLatest = () => {
    messages.scrollTop = messages.scrollHeight;
    requestAnimationFrame(() => { messages.scrollTop = messages.scrollHeight; });
  };

  // Bubbles go above the typing indicator, which always stays last.
  const addMessage = (text, role) => {
    const message = document.createElement("p");
    message.className = "v-chat__bubble v-chat__bubble--" + role;
    message.textContent = role === "bot" ? formatBotReply(text) : text;
    messages.insertBefore(message, typing);
    scrollToLatest();
  };
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const text = input.value.trim();
    if (!text || form.dataset.sending === "true") return;
    form.dataset.sending = "true";
    addMessage(text, "user");
    input.value = "";
    typing.hidden = false;
    scrollToLatest();
    const button = form.querySelector("button");
    button.disabled = true;
    try {
      const response = await fetch(widget.dataset.chatUrl, {
        method: "POST",
        headers: { "Content-Type": "application/json", Accept: "application/json", RequestVerificationToken: form.querySelector('input[name="__RequestVerificationToken"]').value },
        body: JSON.stringify({ message: text })
      });
      if (!response.ok) throw new Error("Chat unavailable");
      const result = await response.json();
      addMessage(result.reply || "No response was returned. Please try again.", "bot");
    } catch {
      addMessage("The assistant could not respond. Please try again.", "bot");
    } finally {
      typing.hidden = true;
      scrollToLatest();
      button.disabled = false;
      delete form.dataset.sending;
      if (dialog.open) input.focus();
    }
  });
})();
