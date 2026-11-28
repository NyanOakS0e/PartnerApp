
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
