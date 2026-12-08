
document.getElementById("login-form")?.addEventListener("submit", async (event) => {
    event.preventDefault();

    const form = event.currentTarget;

    try {
        const response = await fetch(form.action, {
            method: "POST",
            body: new FormData(form),
            headers: { Accept: "application/json" }
        });
        const result = await response.json();

        if (response.ok && result.success === true) {
            alert("Login successful." + result.accessToken);
        } else {
            alert(result.message ?? "Login failed.");
        }
    } catch {
        alert("Unable to complete the login request.");
    }
});

document.getElementById("message-producer-form")?.addEventListener("submit", async (event) => {
    event.preventDefault();

    const form = event.currentTarget;
    const button = document.getElementById("message-producer-button");
    const resultElement = document.getElementById("message-producer-result");

    button.disabled = true;
    button.textContent = "Publishing...";
    resultElement.hidden = false;
    resultElement.textContent = "Sending a sample event to RabbitMQ...";

    try {
        const response = await fetch(form.action, {
            method: "POST",
            headers: { Accept: "application/json" }
        });
        const result = await response.json();

        resultElement.textContent = response.ok
            ? JSON.stringify(result, null, 2)
            : (result.message ?? "Message publish failed.");
    } catch {
        resultElement.textContent = "Unable to reach the message producer.";
    } finally {
        button.disabled = false;
        button.textContent = "Test message producer";
    }
});
