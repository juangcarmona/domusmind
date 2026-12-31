---
title: Surface Spec — Chats
status: Canonical
audience: Product / Design / Engineering
scope: Private conversations with the agents, and notices
---

# Surface Spec — Chats

## Visual checks for the current surface

Use flat panels and the shared DomusMind radii for compact controls. The desktop toolbar and send button should fit the compact row scale, while the mobile send target remains 44 px. Keep history and activity readable without adding another surrounding card. On desktop the workspace reaches the shell edges and the composer spans the conversation pane. Limit the measure of message text independently of the workspace width. The web lint command checks for local radius overrides in Chats, Agents and Homes. The browser journey checks the computed composer and button geometry at mobile and desktop widths.

Show a home classification proposal in the turn that requested it. Summarize coverage by home and group expandable device rows by room. Each row shows the Home Assistant identifier and the suggested type. Keep a single batch action beside its expiry, and show the applied count and time in the same card after confirmation.

<!-- pdac:cite id="BC-CHATS" digest="sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625" -->

## Purpose

Each thread is a private conversation between one member and the household's agents. Nobody else is in it. Managers can read the conversations of a child, and the child is told before writing.

<!-- pdac:cite id="FR-CHAT-MANAGE-THREADS" digest="sha256:059bf489e279d4155fa67822e9b92b16d0fa2d975ce96f80b94c6822d430ba35" -->
<!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b" -->
<!-- pdac:cite id="QR-CHAT-PRIVATE-CONTENT" digest="sha256:5edf8e45690acc32381890ef05c78bb36a1b32441fec357922108dd477635c85" -->

## Layout

On wide screens, the history and **New chat** stay to the left of the conversation. The history and the conversation scroll independently, with the composer at the bottom. On a phone, **History** opens the list, and nothing scrolls sideways.

The tabs of the header are **Conversations** and **Agents**. Cameras are shown in each home, not here. The header also leads to the remembered references, the notices and, for a manager, the chats of the children. Each one replaces the conversation, and the same button returns to it.

## Messages

A message needs no mention. An answer names the agent and the endpoint of the model that produced it, and its activity shows what each agent did. When no model is available, the message stays and the member is told.

Format answers as Markdown with readable headings, emphasis, lists, links, code and tables. Keep long tables and code within the message width. Suppress embedded HTML and remote images.

## Notices

Results that a person chose to publish appear in the notices of their recipient, with the name of the agent. Nobody can write there.
