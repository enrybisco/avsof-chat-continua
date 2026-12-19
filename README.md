# AVSOF Chat Continua

Follow a long task in Codex without losing the work you asked for first. The checklist keeps completed steps visible, adds follow-up requests in order and shows what the agent is working on now.

![The Windows bar showing the active mobile checkout test and three of six steps complete](plugins/avsof-chat-continua/screenshots/progress.png)

Open the bar to see the whole list. Click any step to read what was checked. **Review steps** replays earlier states. **Current status** brings you back to the live list. Click outside to collapse the panel.

![Two expanded items with evidence, an active test and the Review steps control](plugins/avsof-chat-continua/screenshots/details.png)

Both images show the Windows component with an example checkout task.

## Install in Codex

Choose one installation method. To use the AVSOF marketplace, run these commands in a terminal with the Codex CLI installed.

```sh
codex plugin marketplace add enrybisco/avsof-chat-continua
codex plugin add avsof-chat-continua@avsof
```

For just the skill, use the Skills CLI in a project.

```sh
npx skills add enrybisco/avsof-chat-continua --skill avsof-chat-continua -a codex
```

Start a new chat and ask for the checklist. Try this prompt.

> Use $avsof-chat-continua to review the checkout layout. Keep the checklist updated while you work. Add any follow-ups to the same list.

The agent can respond to a follow-up once the client delivers it. The skill does not change message delivery settings. A message still waiting in the client's queue is not visible to the skill.

## Enable the optional Windows bar

The checklist works in conversation without an executable. The floating bar needs Windows x64, .NET Framework 4.8, Python 3.10 or later and a local desktop session with a writable visualization directory. Review the [Windows source](plugins/avsof-chat-continua/skills/avsof-chat-continua/scripts/Progress.cs) and build it in the installed skill directory. For the plugin, start at the installed plugin root printed by Codex.

```powershell
Set-Location ./skills/avsof-chat-continua
./scripts/build.ps1
```

To opt in, ask Codex to open the live Windows bar in the current chat. Updating the checklist alone never opens the companion window. The helper uses Windows accessibility information to match the chat title and locate its input area in the foreground desktop window. It supports the main chat and side tabs when the host exposes the expected controls. The bar is a separate window attached to the host. It cannot reserve space inside the message stream. It may hide during prompts, when space is limited or after a desktop layout change.

## Local data and controls

- Each update comes from the agent. The helper has no access to pending client messages. The expandable summary in a sent message is a snapshot.
- The list stores short titles, states and evidence in the current thread's local visualization directory. Keep private details out of the list. The local helper does not upload the checklist.
- The expanded panel collapses when its window loses focus. Clicking **by AVSOF** opens the [AVSOF website](https://avsof.com/). The helper never polls the mouse or keyboard.
- Close the bar with its close button. The helper also exits after inactivity. To stop using the plugin, disable it in Codex. It makes no changes to the desktop application's files.

Built by [AVSOF](https://avsof.com/). This is an independent add-on.
