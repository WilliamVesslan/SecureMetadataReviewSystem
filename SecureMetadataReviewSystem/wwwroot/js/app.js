const form = document.querySelector("#record-form");
const message = document.querySelector("#message");

const resultSection = document.querySelector("#result");
const recordSummary = document.querySelector("#record-summary");
const reviewProgress = document.querySelector("#review-progress");
const recordStatus = document.querySelector("#record-status");
const metadataFields = document.querySelector("#metadata-fields");

const approveButton = document.querySelector("#approve-button");
const approveMessage = document.querySelector("#approve-message");

const exportButton = document.querySelector("#export-button");
function updateReviewerButtonVisibility() {
    const canReview =
        userHasRole("Reviewer") ||
        userHasRole("Administrator");

    if (approveButton) {
        approveButton.style.display = canReview
            ? "inline-block"
            : "none";
    }

    if (exportButton) {
        exportButton.style.display = canReview
            ? "inline-block"
            : "none";
    }
}
const exportOutput = document.querySelector("#export-output");

const auditButton = document.querySelector("#audit-button");
const auditLog = document.querySelector("#audit-log");

const securityReviewSection =
    document.querySelector("#security-review-section");

const securityReviewButton =
    document.querySelector("#security-review-button");

function updateSecurityReviewButtonVisibility() {
    if (!securityReviewButton) {
        return;
    }

    if (
        userHasRole("SecurityReviewer") ||
        userHasRole("Administrator")
    ) {
        securityReviewButton.style.display = "inline-block";
    } else {
        securityReviewButton.style.display = "none";
    }
}

const securityReviewMessage =
    document.querySelector("#security-review-message");

const securityStatus =
    document.querySelector("#security-status");

const recordIdInput =
    document.querySelector("#record-id");

const loadRecordButton =
    document.querySelector("#load-record-button");

const loadRecordMessage =
    document.querySelector("#load-record-message");

const loadRecordsButton =
    document.querySelector("#load-records-button");

const recordsList =
    document.querySelector("#records-list");

const recordsSearch =
    document.querySelector("#records-search");

const loginEmailInput = document.getElementById("loginEmail");
const loginPasswordInput = document.getElementById("loginPassword");
const loginStatus = document.getElementById("loginStatus");
const loginButton = document.getElementById("loginButton");
const logoutButton = document.getElementById("logoutButton");
const currentUserInfo = document.getElementById("currentUserInfo");

let currentRecordId = null;
let currentUserRoles = [];

async function login() {
    const email = loginEmailInput.value;
    const password = loginPasswordInput.value;

    const response = await fetch("/login?useCookies=true", {
        method: "POST",
        credentials: "include",
        headers: {
            "Content-Type": "application/json"
        },
        credentials: "include",
        body: JSON.stringify({
            email: email,
            password: password
        })
    });

    if (!response.ok) {
        loginStatus.textContent = "Inloggning misslyckades";
        return;
    }

    loginStatus.textContent = "Inloggad som " + email;
    await loadCurrentUser();
}
async function logout() {
    const response = await fetch("/logout", {
        method: "POST",
        credentials: "include"
    });

    if (!response.ok) {
        loginStatus.textContent = "Utloggning misslyckades";
        return;
    }

    loginStatus.textContent = "Inte inloggad";
    currentUserInfo.textContent = "Ingen användarinformation hämtad";
    currentUserRoles = [];
    updateSecurityReviewButtonVisibility();
    updateReviewerButtonVisibility();
}
async function loadCurrentUser() {
    const response = await fetch("/api/Auth/me", {
        method: "GET",
        credentials: "include"
    });

    if (!response.ok) {
        currentUserInfo.textContent = "Ingen inloggad användare hämtad";
        return;
    }

    const user = await response.json();

    currentUserRoles = user.roles;
    updateSecurityReviewButtonVisibility();
    updateReviewerButtonVisibility();

    currentUserInfo.textContent =
        `Inloggad som: ${user.email}. Roller: ${currentUserRoles.join(", ")}`;
}
function userHasRole(role) {
    return currentUserRoles.includes(role);
}

loginButton.addEventListener("click", login);
logoutButton.addEventListener("click", logout);

form.addEventListener("submit", async (event) => {
    event.preventDefault();

    const rawText =
        document.querySelector("#raw-text").value.trim();

    const createdBy =
        document.querySelector("#created-by").value.trim();

    message.textContent = "";
    approveMessage.textContent = "";
    exportOutput.textContent = "";
    auditLog.replaceChildren();

    try {
        const response = await fetch("/api/MetadataRecords", {
            method: "POST",
            credentials: "include",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                rawText,
                createdBy
            })
        });

        if (!response.ok) {
            const errorText = await response.text();

            throw new Error(
                errorText || "Metadataärendet kunde inte skapas."
            );
        }

        const record = await response.json();

        message.textContent =
            `Post ${record.id} skapades med status ${translateValue(record.status)}.`;

        message.className = "success";

        showRecord(record);
    } catch (error) {
        console.error(error);

        message.textContent =
            `Ett fel inträffade: ${error.message}`;

        message.className = "error";
        resultSection.hidden = true;
    }
});



function showRecord(record) {
    currentRecordId = record.id;

    approveMessage.textContent = "";
    securityReviewMessage.textContent = "";
    exportOutput.textContent = "";
    auditLog.replaceChildren();

    recordSummary.textContent =
        `Post-ID: ${record.id}`;

    recordStatus.textContent =
        `Status: ${translateValue(record.status)}`;

    if (
        record.hasSuspiciousInstruction &&
        !record.securityReviewed
    ) {
        securityReviewSection.hidden = false;
    } else {
        securityReviewSection.hidden = true;
    }

    if (record.securityReviewed) {
        securityStatus.hidden = false;

        securityStatus.textContent =
            `Säkerhetsgranskad av ${record.securityReviewedBy}.`;
    } else {
        securityStatus.hidden = true;
        securityStatus.textContent = "";
    }

    metadataFields.replaceChildren();

    updateReviewProgress(record.fields);
    updateApproveButton(record.fields);
    updateExportButton(record.status);
    updateApprovedState(record.status);

    for (const field of record.fields) {
        const fieldElement = document.createElement("div");

        const heading = document.createElement("h4");
        heading.textContent = getFieldLabel(field.fieldName);

        const suggestedValue = document.createElement("p");
        suggestedValue.textContent =
            `Föreslaget värde: ${field.suggestedValue}`;

        const confidence = document.createElement("p");
        confidence.textContent =
            `Säkerhet: ${Math.round(field.confidence * 100)} %`;

        const reviewStatusElement = document.createElement("p");
        reviewStatusElement.textContent =
            `Granskningsstatus: ${translateValue(field.reviewStatus)}`;

        const input = document.createElement("input");
        input.type = "text";
        input.value = field.finalValue;
        input.id = `field-${field.id}`;

        const saveButton = document.createElement("button");
        saveButton.type = "button";
        saveButton.textContent =
            "Spara och markera som granskad";

        const fieldMessage = document.createElement("p");

        saveButton.addEventListener("click", async () => {
            const newValue = input.value.trim();

            fieldMessage.textContent = "";

            if (!newValue) {
                fieldMessage.textContent =
                    "Värdet får inte vara tomt.";

                fieldMessage.className = "error";
                return;
            }

            try {
                const response = await fetch(
                    `/api/MetadataRecords/${record.id}/fields/${field.id}`,
                    {
                        method: "PUT",
                        credentials: "include",
                        headers: {
                            "Content-Type": "application/json"
                        },
                        body: JSON.stringify({
                            finalValue: newValue,
                            reviewStatus: "Reviewed",
                            userId: "reviewer1"
                        })
                    }
                );

                if (!response.ok) {
                    const errorText = await response.text();

                    throw new Error(
                        errorText ||
                        "Ändringen kunde inte sparas."
                    );
                }

                const updatedField = await response.json();

                field.reviewStatus = updatedField.reviewStatus;
                field.finalValue = updatedField.finalValue;

                updateReviewProgress(record.fields);
                updateApproveButton(record.fields);

                reviewStatusElement.textContent =
                    `Granskningsstatus: ${translateValue(updatedField.reviewStatus)}`;

                fieldMessage.textContent =
                    `Sparat: ${updatedField.finalValue}`;

                fieldMessage.className = "success";
            } catch (error) {
                console.error(error);

                fieldMessage.textContent =
                    `Fel: ${error.message}`;

                fieldMessage.className = "error";
            }
        });

        fieldElement.append(
            heading,
            suggestedValue,
            confidence,
            reviewStatusElement,
            input,
            saveButton,
            fieldMessage
        );

        metadataFields.append(fieldElement);
    }

    resultSection.hidden = false;
}



approveButton.addEventListener("click", async () => {
    if (currentRecordId === null) {
        approveMessage.textContent =
            "Ingen post är vald.";

        approveMessage.className = "error";
        return;
    }

    approveMessage.textContent = "";

    try {
        const response = await fetch(
            `/api/MetadataRecords/${currentRecordId}/approve`,
            {
                method: "POST",
                credentials: "include",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    userId: "reviewer1"
                })
            }
        );

        if (!response.ok) {
            const errorText = await response.text();

            throw new Error(
                errorText || "Posten kunde inte godkännas."
            );
        }

        const approvedRecord = await response.json();

        updateExportButton(approvedRecord.status);
        updateApprovedState(approvedRecord.status);

        recordStatus.textContent =
            `Status: ${translateValue(approvedRecord.status)}`;

        approveMessage.textContent =
            `Post ${approvedRecord.id} är nu godkänd.`;

        approveMessage.className = "success";

        recordSummary.textContent =
            `Post-ID: ${approvedRecord.id}`;
    } catch (error) {
        console.error(error);

        approveMessage.textContent =
            `Fel: ${error.message}`;

        approveMessage.className = "error";
    }
});



securityReviewButton.addEventListener("click", async () => {
    if (currentRecordId === null) {
        securityReviewMessage.textContent =
            "Ingen post är vald.";

        securityReviewMessage.className = "error";
        return;
    }

    securityReviewMessage.textContent = "";

    try {
        const response = await fetch(
            `/api/MetadataRecords/${currentRecordId}/security-review`,
            {
                method: "POST",
                credentials: "include",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    userId: "security-reviewer1"
                })
            }
        );

        if (!response.ok) {
            const errorText = await response.text();

            throw new Error(
                errorText ||
                "Säkerhetsgranskningen kunde inte sparas."
            );
        }

        const reviewedRecord = await response.json();

        securityReviewMessage.textContent =
            `Post ${reviewedRecord.id} är säkerhetsgranskad.`;

        securityReviewMessage.className = "success";

        securityReviewSection.hidden = true;

        securityStatus.hidden = false;
        securityStatus.textContent =
            `Säkerhetsgranskad av ${reviewedRecord.securityReviewedBy}.`;

        recordSummary.textContent =
            `Post-ID: ${reviewedRecord.id}`;
    } catch (error) {
        console.error(error);

        securityReviewMessage.textContent =
            `Fel: ${error.message}`;

        securityReviewMessage.className = "error";
    }
});


/*
    Exportera en godkänd post som JSON.
*/
exportButton.addEventListener("click", async () => {
    if (currentRecordId === null) {
        exportOutput.textContent =
            "Ingen post är vald.";

        return;
    }

    exportOutput.textContent = "";

    try {
        const response = await fetch(
            `/api/MetadataRecords/${currentRecordId}/export`,
            {
                credentials: "include"
            }
        );

        if (!response.ok) {
            const errorText = await response.text();

            throw new Error(
                errorText || "Posten kunde inte exporteras."
            );
        }

        const exportedRecord = await response.json();

        exportOutput.textContent =
            JSON.stringify(exportedRecord, null, 2);
    } catch (error) {
        console.error(error);

        exportOutput.textContent =
            `Fel: ${error.message}`;
    }
});


/*
    Hämta och visa postens auditlogg.
*/
auditButton.addEventListener("click", async () => {
    if (currentRecordId === null) {
        auditLog.textContent =
            "Ingen post är vald.";

        return;
    }

    auditLog.replaceChildren();

    try {
        const response = await fetch(
            `/api/MetadataRecords/${currentRecordId}`,
            {
                credentials: "include"
            }
        );

        if (!response.ok) {
            const errorText = await response.text();

            throw new Error(
                errorText || "Auditloggen kunde inte hämtas."
            );
        }

        const record = await response.json();


        if (
            !record.auditLogs ||
            record.auditLogs.length === 0
        ) {
            auditLog.textContent =
                "Det finns inga loggade händelser.";

            return;
        }

        for (const log of record.auditLogs) {
            const logEntry =
                document.createElement("article");

            const action =
                document.createElement("h4");

            action.textContent =
                getActionLabel(log.action);

            const user =
                document.createElement("p");

            user.textContent =
                `Användare: ${log.userId}`;

            const field =
                document.createElement("p");

            field.textContent =
                `Fält: ${getFieldLabel(log.fieldName)}`;

            const change =
                document.createElement("p");

            change.textContent =
                `Ändring: ${translateValue(log.oldValue)} → ${translateValue(log.newValue)}`;

            const time =
                document.createElement("p");

            time.textContent =
                `Tid: ${formatSwedishTime(log.createdAt)}`;

            logEntry.append(
                action,
                user,
                field,
                change,
                time
            );

            auditLog.append(logEntry);
        }
    } catch (error) {
        console.error(error);

        auditLog.textContent =
            `Fel: ${error.message}`;
    }
});


/*
    Hämta en befintlig post via id.
*/
loadRecordButton.addEventListener("click", async () => {
    const recordId = Number(recordIdInput.value);

    loadRecordMessage.textContent = "";

    if (!Number.isInteger(recordId) || recordId < 1) {
        loadRecordMessage.textContent =
            "Ange ett giltigt post-ID.";

        loadRecordMessage.className = "error";
        return;
    }

    try {
        const response = await fetch(
            `/api/MetadataRecords/${recordId}`,
            {
                credentials: "include"
            }
        );

        if (!response.ok) {
            throw new Error("Posten kunde inte hittas.");
        }

        const record = await response.json();

        showRecord(record);

        loadRecordMessage.textContent =
            `Post ${record.id} har hämtats.`;

        loadRecordMessage.className = "success";
    } catch (error) {
        console.error(error);

        loadRecordMessage.textContent =
            `Fel: ${error.message}`;

        loadRecordMessage.className = "error";
    }
});


loadRecordsButton.addEventListener("click", async () => {
    recordsList.replaceChildren();

    try {
        const response = await fetch("/api/MetadataRecords",
            {
                credentials: "include"
            }
        );

        if (!response.ok) {
            throw new Error("Posterna kunde inte hämtas.");
        }

        const records = await response.json();

        const searchTerm = recordsSearch.value
            .trim()
            .toLowerCase();

        const filteredRecords = records.filter(record => {
            const titleField = record.fields?.find(
                field => field.fieldName === "Title"
            );

            const creatorField = record.fields?.find(
                field => field.fieldName === "Creator"
            );

            const title = titleField?.finalValue?.toLowerCase() ?? "";
            const creator = creatorField?.finalValue?.toLowerCase() ?? "";

            return (
                title.includes(searchTerm) ||
                creator.includes(searchTerm)
            );
        });

        if (records.length === 0) {
            recordsList.textContent =
                "Det finns inga poster.";

            return;
        }

        for (const record of filteredRecords) {

            const recordElement =
                document.createElement("article");

            const heading =
                document.createElement("h3");

            heading.textContent =
                `Post ${record.id}`;

            const titleField = record.fields?.find(
                field => field.fieldName === "Title"
            );

            const creatorField = record.fields?.find(
                field => field.fieldName === "Creator"
            );

            const title =
                document.createElement("p");

            title.textContent =
                `Titel: ${titleField?.finalValue ?? "Saknas"}`;

            const creator =
                document.createElement("p");

            creator.textContent =
                `Författare: ${creatorField?.finalValue ?? "Saknas"}`;

            const status = document.createElement("span");

            status.textContent = translateValue(record.status);

            status.style.display = "block";
            status.style.width = "fit-content";
            status.style.margin = "0.7rem 0";
            status.style.padding = "0.35rem 0.8rem";
            status.style.borderRadius = "999px";
            status.style.fontWeight = "bold";
            status.style.lineHeight = "1.2";

            if (record.status === "Approved") {
                status.style.color = "#244b31";
                status.style.backgroundColor = "#dcebdc";
                status.style.border = "1px solid #7ea384";
            } else {
                status.style.color = "#6f3f22";
                status.style.backgroundColor = "#f3e3cf";
                status.style.border = "1px solid #c89b67";
            }

            if (record.status === "Approved") {
                status.classList.add("approved");
            } else {
                status.classList.add("needs-review");
            }

            const createdBy =
                document.createElement("p");

            createdBy.textContent =
                `Skapad av: ${record.createdBy}`;

            const createdAt =
                document.createElement("p");

            createdAt.textContent =
                `Skapad: ${formatSwedishTime(record.createdAt)}`;

            const openButton = document.createElement("button");
            openButton.type = "button";
            openButton.textContent = "Öppna post";

            openButton.addEventListener("click", async () => {
                const response = await fetch(
                    `/api/MetadataRecords/${record.id}`,
                    {
                        credentials: "include"
                    }
                );

                if (!response.ok) {
                    recordsList.textContent =
                        "Posten kunde inte öppnas.";
                    return;
                }

                const fullRecord = await response.json();

                showRecord(fullRecord);
            });

            const deleteButton = document.createElement("button");
            deleteButton.type = "button";
            deleteButton.textContent = "Radera post";
            if (!userHasRole("Administrator")) {
                deleteButton.style.display = "none";
            }

            deleteButton.addEventListener("click", async () => {
                const confirmed = confirm(
                    `Vill ni verkligen radera post ${record.id}?`
                );

                if (!confirmed) {
                    return;
                }

                const response = await fetch(
                    `/api/MetadataRecords/${record.id}`,
                    {
                        method: "DELETE",
                        credentials: "include",
                        headers: {
                            "Content-Type": "application/json"
                        },
                        body: JSON.stringify({
                            userId: "reviewer1"
                        })
                    }
                );

                if (!response.ok) {
                    recordsList.textContent =
                        "Posten kunde inte raderas.";
                    return;
                }

                recordElement.remove();
            });

            recordElement.append(
                heading,
                title,
                creator,
                status,
                createdBy,
                createdAt,
                openButton,
                deleteButton
            );

            recordElement.append(
                heading,
                title,
                creator,
                status,
                createdBy,
                createdAt,
                openButton,
                deleteButton
            );

            recordsList.append(recordElement);
        }
    } catch (error) {
        console.error(error);

        recordsList.textContent =
            `Fel: ${error.message}`;
    }
});


function updateReviewProgress(fields) {
    const reviewedCount = fields.filter(
        field => field.reviewStatus === "Reviewed"
    ).length;

    reviewProgress.textContent =
        `${reviewedCount} av ${fields.length} metadatafält är granskade.`;
}


function updateApproveButton(fields) {
    const reviewedCount = fields.filter(
        field => field.reviewStatus === "Reviewed"
    ).length;

    approveButton.disabled =
        reviewedCount !== fields.length;

    approveButton.textContent =
        approveButton.disabled
            ? "Granska alla fält före godkännande"
            : "Godkänn post";
}


function updateExportButton(status) {
    const isApproved = status === "Approved";

    exportButton.disabled = !isApproved;

    exportButton.textContent =
        isApproved
            ? "Exportera JSON"
            : "Godkänn posten före export";
}


function updateApprovedState(status) {
    const isApproved = status === "Approved";

    if (isApproved) {
        approveButton.disabled = true;
        approveButton.textContent = "Posten är godkänd";
    }
}


function getActionLabel(action) {
    const actionLabels = {
        UpdatedField: "Metadatafält ändrat",
        ApprovedRecord: "Post godkänd",
        SecurityReviewedRecord:
            "Säkerhetsgranskning genomförd"
    };

    return actionLabels[action] ?? action;
}


function getFieldLabel(fieldName) {
    const fieldLabels = {
        Creator: "Författare",
        Title: "Titel",
        Year: "Utgivningsår",
        Place: "Utgivningsort",
        Publisher: "Förlag",
        Status: "Status",
        SecurityReviewed: "Säkerhetsgranskning"
    };

    return fieldLabels[fieldName] ?? fieldName;
}


function translateValue(value) {
    const valueLabels = {
        True: "Ja",
        False: "Nej",
        NeedsReview: "Behöver granskas",
        Approved: "Godkänd",
        Pending: "Väntar på granskning",
        Reviewed: "Granskad"
    };

    return valueLabels[value] ?? value;
}


function formatSwedishTime(createdAt) {
    const utcTime = createdAt.endsWith("Z")
        ? createdAt
        : `${createdAt}Z`;

    return new Date(utcTime).toLocaleString(
        "sv-SE",
        {
            timeZone: "Europe/Stockholm"
        }
    );
}