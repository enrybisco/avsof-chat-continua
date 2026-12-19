---
name: avsof-chat-continua
description: Maintain an ordered task checklist when users ask for visible progress, live status in Codex chats, or follow-up questions during a multi-step task. Preserve completed items and the original deliverable.
---

# AVSOF Chat Continua

Use one list for the current task. Give each step a stable lowercase ID and a title of 1–10 words in the user's language. Keep the same title, order and completed items when a follow-up arrives. Add new work to the end. Update only the affected item when the user clarifies an existing request.

Answer brief questions as progress updates and resume the unfinished work. Apply corrections immediately. Respect explicit stops and replacements. Mark completion only after a check or an actual answer. Record brief evidence. Include the full requested result at delivery.

Use the native plan if available. If the Windows component is installed and the user wants live progress, update the local list **during** the task. Avoid repeating a full checklist with each message. When local writes or the required host features are unavailable, maintain the checklist in the conversation.

## Windows desktop chat

Run the following operations from this skill directory using Python 3.10 or later. Do not change global instructions, settings, app files or execution policies. Use only a writable visualization directory explicitly supplied by the session for the current `CODEX_THREAD_ID`. Substitute that absolute directory for DIR. Keep all titles and evidence free of confidential information.

1. Read the current list with `python -B -X utf8 scripts/progress.py DIR read`.
2. Send a UTF-8 JSON array of changed items on standard input to `python -B -X utf8 scripts/progress.py DIR update`. The first update could be `[{"id":"layout","title":"Check mobile layout","status":"active"},{"id":"report","title":"Report findings","status":"pending"}]`.
3. Only open a Windows bar if the user explicitly requests it in this chat. Explain that it runs a local window, uses Windows accessibility to find the matching chat and shows a “by AVSOF” link that opens https://avsof.com/ only on click. If the user has built the optional component and requested it, run `python -B -X utf8 scripts/progress.py DIR live "Exact title"` once with this chat's title. Verify the visible status in `chat-continua.live`. If it cannot be shown, keep the conversational list. A normal list update never launches any program.
4. Update the same file on each change. For example, send `[{"id":"layout","status":"done","evidence":"Checked at 320 and 390 pixels."},{"id":"report","status":"active"}]`. Supported states are `pending`, `active`, `done` and `blocked`. Keep one active step at a time. Give a reason for reopening a completed step.
5. To reflect a project checklist, pass its authorized Markdown path after `update` and include `item` with the exact text that follows the checkbox. Only matching items are read into the list. Never upload the checklist or its contents.
6. Reconcile all outstanding requests. Close the active step, or record the blocker. Include the interactive `chat-continua.html` snapshot at delivery only when the host supports inline visualizations. Earlier snapshots are static. A closed overlay stays closed until a new explicit activation.

The Windows bar follows the matching main or side panel, reads its local progress file, and hides when the host loses foreground focus. Never attach it to a different or ambiguous chat. Use a concise text update if matching fails. An agent can only process messages after the client delivers them.
