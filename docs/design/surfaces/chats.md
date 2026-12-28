---
title: Surface Spec — Chats
status: Canonical
audience: Product / Design / Engineering
scope: Household conversations and explicit read-only assistant questions
---

# Surface Spec — Chats

## Visual checks for the current surface

Use flat panels and the shared DomusMind radii for compact controls. The desktop toolbar and send button should fit the compact row scale, while the mobile send target remains 44 px. Keep history and activity readable without adding another surrounding card. On desktop the workspace reaches the shell edges and the composer spans the conversation pane. Limit the measure of message text independently of the workspace width. The web lint command checks for local radius overrides in Chats, Agents and Homes. The browser journey checks the computed composer and button geometry at mobile and desktop widths.

Show a home classification proposal in the turn that requested it. Summarize coverage by home and group expandable device rows by room. Each row shows the Home Assistant identifier and the suggested type. Keep a single batch action beside its expiry, and show the applied count and time in the same card after confirmation.

<!-- pdac:cite id="BC-CHATS" digest="sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19" -->

## Purpose

> In current Chats, each thread is a private conversation between one member and the household's agents. On wide screens, the history and **New chat** stay to the left of the conversation. The history list and transcript scroll independently, with the composer at the bottom of the conversation. On mobile, History opens the conversation list. Agent activity shows the recorded contributions for an answer. The sections below describe the earlier shared-thread surface.

The web Chats surface gives household members one place to coordinate in household conversations and private groups, with an explicitly invoked, read-only `@dm` assistant.

<!-- pdac:cite id="FR-CHAT-MANAGE-THREADS" digest="sha256:059bf489e279d4155fa67822e9b92b16d0fa2d975ce96f80b94c6822d430ba35" -->

## Layout

Desktop uses the standard shell with a compact page header, a conversation list at the left, and the selected conversation in the main canvas. The conversation list shows the title and whether the thread is household-wide or a private group. The selected conversation shows messages in time order and a composer at the bottom.

On mobile, the same conversation list and message view stack vertically. The list stays compact and scrollable; message content and the composer use the available width without horizontal scrolling.

## Conversation creation

The page header has one primary action, **New conversation**. The creation panel asks for a title and conversation type. Household conversations include all household members. Private groups let the creator select the other participants; the creator is added automatically. The panel can be dismissed without saving.

## Messages and assistant use

Messages show the author's name and local time. Assistant replies are visually distinguished and remain in the conversation where they were requested. The composer identifies the `@dm` invocation and has a 4000-character limit.

Chats shows an external-provider notice when the selected assistant sends questions and household context outside the deployment. Ordinary messages are not sent to the assistant.

<!-- pdac:cite id="BR-CHAT-ASSISTANT-READ-ONLY" digest="sha256:448795bb447986548ba1c0cf9e9aa432ab4a1779885f831273a34b8b64e1a3b6" -->
<!-- pdac:cite id="QR-CHAT-PRIVATE-CONTENT" digest="sha256:5edf8e45690acc32381890ef05c78bb36a1b32441fec357922108dd477635c85" -->

Format assistant replies as Markdown with readable headings, emphasis, lists, links, code and tables. Keep long tables and code within the message width. Suppress embedded HTML and remote images in replies.

## Privacy and access

Only participants can find, read or post to a private group. A rejected request does not reveal the title or message content. The page does not show member details for a thread the current member cannot access.

<!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae" -->
