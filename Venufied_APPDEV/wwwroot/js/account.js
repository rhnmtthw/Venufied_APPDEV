(() => {
  const passwordToggle = document.querySelector("[data-password-toggle]");
  if (passwordToggle) {
    const password = document.getElementById(passwordToggle.getAttribute("aria-controls"));
    passwordToggle.hidden = false;
    passwordToggle.addEventListener("click", () => {
      const visible = password.type === "password";
      password.type = visible ? "text" : "password";
      passwordToggle.textContent = visible ? "Hide" : "Show";
      passwordToggle.setAttribute("aria-pressed", String(visible));
    });
  }

  const role = document.querySelector("#Role");
  const invite = document.querySelector("[data-admin-invite]");
  if (role && invite) {
    role.addEventListener("change", () => {
      invite.open = role.selectedOptions[0]?.text === "FAMO administrator";
    });
  }

  const form = document.querySelector("[data-otp-form]");
  if (!form) return;
  const code = form.elements.otpCode;
  const group = form.querySelector("[data-otp-digits]");
  const label = form.querySelector("[data-otp-label]");
  const digits = Array.from({ length: 6 }, (_, index) => {
    const digit = document.createElement("input");
    digit.type = "text";
    digit.className = "v-input";
    digit.inputMode = "numeric";
    digit.autocomplete = index === 0 ? "one-time-code" : "off";
    digit.required = true;
    digit.pattern = "[0-9]";
    digit.setAttribute("aria-label", "Digit " + (index + 1) + " of 6");
    group.append(digit);
    return digit;
  });
  const sync = () => { code.value = digits.map((digit) => digit.value).join(""); };
  const distribute = (value, index) => {
    const characters = value.replace(/[^0-9]/g, "");
    if (characters.length === digits.length) index = 0;
    if (!characters) { digits[index].value = ""; sync(); return; }
    [...characters].slice(0, digits.length - index).forEach((character, offset) => {
      digits[index + offset].value = character;
    });
    sync();
    digits[Math.min(index + characters.length, digits.length - 1)].focus();
  };
  digits.forEach((digit, index) => {
    digit.addEventListener("input", () => distribute(digit.value, index));
    digit.addEventListener("paste", (event) => {
      event.preventDefault();
      distribute(event.clipboardData.getData("text"), index);
    });
    digit.addEventListener("keydown", (event) => {
      if (event.key === "Backspace" && !digit.value && index > 0) {
        event.preventDefault();
        digits[index - 1].value = "";
        digits[index - 1].focus();
        sync();
      }
    });
    digit.addEventListener("focus", () => digit.select());
  });
  code.type = "hidden";
  group.hidden = false;
  label.hidden = true;
})();
