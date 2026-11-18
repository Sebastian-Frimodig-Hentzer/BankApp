const kind = document.querySelector("#Kind");
const target = document.querySelector("#TargetId");
const targetField = document.querySelector("#target-field");

function updateTarget() {
    const isTransfer = kind.value === "Transfer";
    targetField.hidden = !isTransfer;
    target.disabled = !isTransfer;
    target.required = isTransfer;
}

kind.addEventListener("change", updateTarget);
updateTarget();

const more = document.querySelector("#more-transactions");
const rows = document.querySelector("#transactions");
const status = document.querySelector("#transaction-status");

more?.addEventListener("click", async () => {
    more.disabled = true;
    status.textContent = "Hämtar transaktioner …";
    try {
        const url = new URL(more.dataset.url, window.location.origin);
        url.searchParams.set("before", more.dataset.before);
        const response = await fetch(url, { headers: { Accept: "application/json" } });
        if (!response.ok || response.redirected) {
            throw new Error("Hämtningen misslyckades.");
        }

        const page = await response.json();
        for (const item of page.rows) {
            const row = rows.insertRow();
            for (const key of ["date", "type", "operation", "amount", "balance"]) {
                const cell = row.insertCell();
                cell.textContent = item[key] ?? "";
                if (key === "amount" || key === "balance") {
                    cell.classList.add("text-end");
                }
            }
        }

        more.hidden = page.next === null;
        more.dataset.before = page.next;
        status.textContent = more.hidden ? "Alla transaktioner visas." : "";
    } catch {
        status.textContent = "Det gick inte att hämta fler transaktioner. Försök igen.";
    } finally {
        more.disabled = false;
    }
});
