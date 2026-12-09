"use strict";

/**
 * Appends SQL statement text scoped by the server to this response.
 * @param {XMLHttpRequest} XHR The completed Ajax request.
 * @returns {void}
 */
app.AppendWorkspaceSql = function (XHR) {
    if (XHR.status !== 200 || !XHR.getResponseHeader("Content-Type")?.includes("application/json")) {
        return;
    }

    const Response = XHR.responseType === "json" ? XHR.response : JSON.parse(XHR.responseText);
    for (const Statement of Response?.SqlStatements || Response?.Packet?.SqlStatements || []) {
        tp.LogBox.AppendLine(Statement);
    }
};
