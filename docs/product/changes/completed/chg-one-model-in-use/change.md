---
id: CHG-ONE-MODEL-IN-USE
type: product-change
title: Say which model is in use and stop offering a route that does nothing
status: applied
base-revision: '6a40f66e'
operations:
  add: []
  modify:
    - TERM-ASSISTANT-PROVIDER-TARGET
    - BR-HOUSEHOLD-CONTENT-PROCESSING
    - QR-ASSISTANT-PROVIDER-PRIVACY
    - FR-CHAT-ASK-ASSISTANT
    - FR-TELEGRAM-REPLY
    - TERM-TELEGRAM-ATTRIBUTION
    - CON-PRODUCT-NO-MAGIC-AUTOMATION
    - BC-CHATS
    - BR-CHAT-MEMBER-ACCESS
  remove:
    - UC-ASSISTANT-CONFIGURE-PROVIDERS
    - FR-ASSISTANT-CONFIGURE-PROVIDERS
    - BR-ASSISTANT-PROVIDER-FALLBACK
    - BR-CHAT-ASSISTANT-READ-ONLY
unaffected:
  - id: BR-AGENDA-ANSWER
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-AGENT-INITIATIVE
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:1ebd7deb4c99746c32e21f4e5ce9dea77a6407769c9e589f6867564e55f26a35
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-DIRECT-READS-WITHOUT-AGENTS
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:916f9dbf2e903d77dec5ef2886272f04166bde59cd82ceb8c716b65e622fb3d7
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-FAMILY-ACTION-CONFIRMATION
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-INTERPRETATION-HAS-NO-AUTHORITY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:02ff17a9d19385f9c80a3d4eac524f95c4268256f9789689ce9eeaa73fcb2d84
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-OWL-SPEAKS
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:674b5628a71081f219fca83bb4d0601807830696c799ece5c85907d5c2982af8
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-QUIET-HOURS
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-RECENT-MESSAGES
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:f39f0ea656865a66efd543d6918947fb7c9cd7de22940ab781cdc20184688ef7
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-REMINDER-DELIVERY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:2501bef37723e57ffb0a0b010c0c45378463edb6dc7b4f6c72b43b481e9064d6
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-STANDING-PERMISSION
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:c55674d7b3e69516bb9524b7d63c417a21be91c64e313edb2c8504c791ba37a6
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-TELEGRAM-CLOSED-AUDIENCE
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-TELEGRAM-CONVERSATIONS
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:29b4d3d46dae0782eab84ed86c3596649cc02e4994497e7602746c222141e6ec
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-TELEGRAM-DELIVERY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BR-TELEGRAM-JOB-POLICY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: BC-CALENDAR
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    cause-digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    reason: "One consequence is reworded. The constraint stays."
  - id: BC-FAMILY
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    cause-digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    reason: "One consequence is reworded. The constraint stays."
  - id: BC-LISTS
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    reason: "One consequence is reworded. The constraint stays."
  - id: BC-MEAL-PLANNING
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd
    cause-digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    reason: "One consequence is reworded. The constraint stays."
  - id: BC-RESPONSIBILITIES
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    cause-digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    reason: "One consequence is reworded. The constraint stays."
  - id: BC-TASKS
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    reason: "One consequence is reworded. The constraint stays."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: QR-ASSISTANT-PROVIDER-PRIVACY
    relationship: applies-to
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:e5af6ef8d8e25413ac0c33b55148bd260e722b82deefb5953b2c6027a3668e1d
    reason: "The protection stays. Only the mention of a route and its fallback goes away."
  - id: UC-TELEGRAM-ASK
    cause: QR-ASSISTANT-PROVIDER-PRIVACY
    relationship: applies-to
    digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    cause-digest: sha256:e5af6ef8d8e25413ac0c33b55148bd260e722b82deefb5953b2c6027a3668e1d
    reason: "The protection stays. Only the mention of a route and its fallback goes away."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-CHAT-USE-CONVERSATIONS
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:12e1a2b26668e20638db0d364e57ee0c210b5a26c23c99bab55fcbdd7e51f2c2
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-ASK
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-GIVE-NOTICE
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-PUBLISH
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-REMIND
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-ASSISTANT-RESPONSE
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:260d7b76f983b758021a5159b367a63db057b994c5e3f31be456888cdd5319fa
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-CHAT-MESSAGE
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:38f6565f9927a43bcd3c6da52be95191a64d5421fdaecd8429c2e9eaacadda4c
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-CHAT-THREAD
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-CURRENT-LIST
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:34906d46c85d7e7f98e59a327513df7c0ac6cd98d6ddd6c9eac3f97a23c46c40
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-FAMILY-ACTION-OFFER
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:3eebfe13dda8d98033f0ac75ce7dc6c7afc1077da23dcfcdc6ebd537625e2ccb
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-FAMILY-ACTION-POLICY
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:136e1da3da47ba2190860e19bf0b61c29eedb981edb8c18a6beba1d1ccb6cd3a
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-NOTICES-THREAD
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:1531980986198030cbda41959514e90b6f798c9156bd27f997e15ddaf6187030
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-RECENT-MESSAGES
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:422da20d5bf21dcce6a2917ced6fc35e86269c2c75a31191d08ac5907ce8f2ec
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-BOT-IDENTITY
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:04ec63cba2ff4a52b9856c217609d7196ef1a99758a64fc62bcd1ec466e7124f
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-CONVERSATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:0abe3bddfbd24bf44597910eeabee0b4e02dbc1da26cb72f1e19c889344b2958
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-DELIVERY-OUTCOME
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-EXPLICIT-MENTION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:3dee848153d05168cafc33ad471688635e63a130ede989a6737d51893a4df688
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-FAMILY-GROUP
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:ef2d427deb7beebc69409a292cb9ae9181cf49ba4a4ad3668d45cdd460ba2c94
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-GROUP-ANSWER
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:483abaa9331b0540e1866a559001733887f7df5cc57bc799c25634440cf0b5bd
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: TERM-TELEGRAM-JOB-AUTHORIZATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:9925794b1be6696a5f5ac1cd2fe8c54182f1c4da36b0c5202bfa7e4b57d92611
    cause-digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    reason: "One external relationship is reworded. Responsibilities and boundaries stay."
  - id: FR-CHAT-MANAGE-THREADS
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: derived-from
    digest: sha256:059bf489e279d4155fa67822e9b92b16d0fa2d975ce96f80b94c6822d430ba35
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: FR-TELEGRAM-CONVERSATIONS
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: derived-from
    digest: sha256:951711429dea5e19ae334836c24c0bace8a36a4e985f309a2d194e1dfc021f05
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: UC-ASK-ABOUT-THE-HOME
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:28bd4c5ef7012ce4833478d8f3b6b8d114f0565b010dae01cafd03a54ae2fb0e
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: UC-CHAT-USE-CONVERSATIONS
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:12e1a2b26668e20638db0d364e57ee0c210b5a26c23c99bab55fcbdd7e51f2c2
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: UC-CONTROL-HOME-DEVICE
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:681da9459d7587186568cdf873128f503205e80b8917de3f23ec65654c39d00e
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: UC-DOCUMENTS-ASK-QUESTION
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BR-HOUSEHOLD-CONTENT-PROCESSING
    relationship: governed-by
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:732471187fb2691f6b833e9a2c89b3be238bf6cfa134b28c2d3e9337bdf06fa6
    reason: "The processing limits stay. The product still never changes provider by itself."
  - id: UC-TELEGRAM-ASK
    cause: BR-HOUSEHOLD-CONTENT-PROCESSING
    relationship: governed-by
    digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    cause-digest: sha256:732471187fb2691f6b833e9a2c89b3be238bf6cfa134b28c2d3e9337bdf06fa6
    reason: "The processing limits stay. The product still never changes provider by itself."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-HOUSEHOLD-CONTENT-PROCESSING
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:732471187fb2691f6b833e9a2c89b3be238bf6cfa134b28c2d3e9337bdf06fa6
    reason: "The processing limits stay. The product still never changes provider by itself."
  - id: SB-CHAT-MANAGER-READS-CHILD
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: illustrates
    digest: sha256:a9a275060e7f484dd01ec46fac0aa69fc19bd18dc0c618dfc0efe36f35caee6f
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: SB-CHAT-PRIVATE-STAYS-PRIVATE
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: illustrates
    digest: sha256:455e22f402ff06d21ebb878dc734bb49759c030e4d4bdd55266da3b47f693318
    cause-digest: sha256:d1b8097108c247e3eab395e1328fe8778375cc43d4143d5097f80d7a9c428b3b
    reason: "Only the sentence about threads that no longer exist goes away."
  - id: CON-PRODUCT-CURRENT-SCOPE
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:712cd316aac1fd24611302e73d6ea6188ac716501d36a7ecad9072f8bfc9d0c4
    cause-digest: sha256:0f1372a796260deb6d1a23aa235e8e60f21feaf6258703856675290b1a8093df
    reason: "The term still means an endpoint and model that may receive a request. Only its configuration by a manager goes away."
  - id: QR-CHAT-PRIVATE-CONTENT
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:5edf8e45690acc32381890ef05c78bb36a1b32441fec357922108dd477635c85
    cause-digest: sha256:0f1372a796260deb6d1a23aa235e8e60f21feaf6258703856675290b1a8093df
    reason: "The term still means an endpoint and model that may receive a request. Only its configuration by a manager goes away."
  - id: QR-TELEGRAM-PRIVACY
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:0f1372a796260deb6d1a23aa235e8e60f21feaf6258703856675290b1a8093df
    reason: "The term still means an endpoint and model that may receive a request. Only its configuration by a manager goes away."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:0f1372a796260deb6d1a23aa235e8e60f21feaf6258703856675290b1a8093df
    reason: "The term still means an endpoint and model that may receive a request. Only its configuration by a manager goes away."
  - id: BR-OWL-SPEAKS
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:674b5628a71081f219fca83bb4d0601807830696c799ece5c85907d5c2982af8
    cause-digest: sha256:c51eee192b3caacbd78524ea25d046bc4a3a7860186c4976616381b5fb272f37
    reason: "Only the mention of fallback goes away."
  - id: BR-TELEGRAM-DELIVERY
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    cause-digest: sha256:c51eee192b3caacbd78524ea25d046bc4a3a7860186c4976616381b5fb272f37
    reason: "Only the mention of fallback goes away."
  - id: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    cause-digest: sha256:c51eee192b3caacbd78524ea25d046bc4a3a7860186c4976616381b5fb272f37
    reason: "Only the mention of fallback goes away."
  - id: TERM-TELEGRAM-GROUP-ANSWER
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:483abaa9331b0540e1866a559001733887f7df5cc57bc799c25634440cf0b5bd
    cause-digest: sha256:c51eee192b3caacbd78524ea25d046bc4a3a7860186c4976616381b5fb272f37
    reason: "Only the mention of fallback goes away."
  - id: UC-TELEGRAM-ASK
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    cause-digest: sha256:c51eee192b3caacbd78524ea25d046bc4a3a7860186c4976616381b5fb272f37
    reason: "Only the mention of fallback goes away."
  - id: UC-TELEGRAM-PUBLISH
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    cause-digest: sha256:c51eee192b3caacbd78524ea25d046bc4a3a7860186c4976616381b5fb272f37
    reason: "Only the mention of fallback goes away."
---

## Problem

A manager can order up to three assistant providers with fallback, but no request uses that route. The screen and the Telegram consent name a hosted model while a local one answers. The model also keeps rules for shared web threads that no longer exist.

## Intended Product Outcome

Members see the model that really answers and whether it is local. The installation configures it. If it cannot answer, the request is unavailable.

## Rationale

The owner decided on 30 December 2026 to have no hosted models for now, without discarding them later. A false statement about who processes household information is worse than none.

## Affected Product Areas

Chats, Telegram and Settings.

## Open Questions

None.

## Product Acceptance

- Settings and the Telegram consent name the model that the installation uses.
- A change of model asks for a new consent in Telegram.
- Only the Notices of each member remain from the earlier threads.

## Out of Scope

Choosing a hosted model, which has its own issue.
