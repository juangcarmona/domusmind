---
title: "Run DomusMind"
description: "What you need to run DomusMind on your own server, what works today and what is still in preview."
hero:
  headline: "Run it on your own server."
  supportLine: "DomusMind is open source and self-hosted. Setting it up takes real technical skill. Using it does not."
meaning:
  title: "What you need"
  items:
    - "A server at home, or one you control, with Docker and Docker Compose."
    - "A sign-in provider (OIDC) with multi-factor authentication."
    - "An HTTPS reverse proxy in front of DomusMind."
    - "A local AI model, or an OpenAI-compatible service you choose, for the agents."
audience:
  title: "Who it is for"
  items:
    - "Families with someone who enjoys running their own services."
    - "Homes that want AI for everyone, with a say over what each person sees."
    - "People who do not want family life stored by an app company."
    - "Not for you if you want an app that works in two taps. Not yet."
currentState:
  title: "Where it stands"
  groups:
    - title: "Works today"
      items:
        - "Agenda with plans, tasks and routines"
        - "Lists, meals and recipes"
        - "Areas and who takes care of them"
        - "Documents and household belongings"
        - "Outlook calendars, read only"
    - title: "In preview"
      items:
        - "Questions from the family Telegram group"
        - "Agents for the Agenda, shopping, papers and the home"
        - "Home Assistant, with confirmation before a device changes"
    - title: "Release status"
      items:
        - "It runs in its creator's home"
        - "Published versions are release candidates"
        - "Back up your data before every update"
refining:
  title: "Before you connect Telegram or an AI service"
  items:
    - "Telegram is optional. Messages to the bot pass through Telegram's servers and are not end-to-end encrypted."
    - "With a remote AI model, the text needed to answer goes to the service you chose. With a local model it stays on your server."
cta:
  title: "Ready to set it up?"
  body: "The guide covers installation, sign-in, models and backups."
  primaryCta:
    label: "Open the install guide"
    href: "https://github.com/juangcarmona/domusmind/blob/main/deploy/README.md"
  secondaryCta:
    label: "See how it works"
    href: "/how-it-works"
---
