---
id: CHG-FAMILY-EXAMPLES
type: product-change
title: Keep a manager in every household and add the missing examples of Family and access
status: applied
base-revision: '205b5023'
operations:
  add:
    - BR-FAMILY-KEEPS-A-MANAGER
    - SB-FAMILY-LAST-MANAGER-STAYS
    - SB-FAMILY-SET-UP-ONCE
    - SB-FAMILY-NON-MANAGER-ADD-REJECTED
    - SB-FAMILY-SETTINGS-FOR-EVERYONE
    - SB-FAMILY-SETTINGS-NON-MANAGER-REJECTED
    - SB-FAMILY-HOUSEHOLD-ICON
    - SB-FAMILY-DIRECTORY-ORDER
    - SB-FAMILY-DIRECTORY-ACTIONS
    - SB-FAMILY-PET-JOINS-PLANS
    - SB-FAMILY-WORK-KEEPS-PEOPLE
    - SB-FAMILY-MANAGER-KEEPS-OWN-ACCESS
    - SB-FAMILY-INVITATION-OTHER-EMAIL-REJECTED
    - SB-FAMILY-MANAGER-UPDATES-PROFILE
    - SB-ACCESS-SETUP-OPERATOR-ONLY
    - SB-ACCESS-FIRST-ADMINISTRATOR
    - SB-ACCESS-UNKNOWN-ACCOUNT-DENIED
  modify:
    - SB-FAMILY-HOUSEHOLD-CREATED
    - BR-FAMILY-CREATOR-IS-FIRST-MANAGER
    - FR-FAMILY-CREATE-HOUSEHOLD
    - UC-FAMILY-CREATE-HOUSEHOLD
    - FR-FAMILY-ADD-MEMBER
    - UC-FAMILY-ADD-MEMBER
    - BR-FAMILY-PERSON-UNIQUE-IN-HOUSEHOLD
    - FR-FAMILY-HOUSEHOLD-SETTINGS
    - TERM-HOUSEHOLD-SETTINGS
    - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    - FR-FAMILY-MEMBER-DIRECTORY
    - FR-FAMILY-REGISTER-PET
    - FR-FAMILY-IDENTITY-BOUNDARY
    - FR-FAMILY-MANAGE-MEMBER-ACCESS
    - FR-FAMILY-UPDATE-MEMBER-DETAILS
    - UC-FAMILY-UPDATE-MEMBER-DETAILS
    - FR-FAMILY-UPDATE-MEMBER-PROFILE
    - FR-OIDC-SIGN-IN-AND-BOOTSTRAP
    - BR-FAMILY-MANAGERS-ADMINISTER
    - BR-FAMILY-OWNS-HOUSEHOLD-STRUCTURE
    - BC-FAMILY
    - TERM-HOUSEHOLD
    - TERM-MANAGER
    - ACT-HOUSEHOLD-MANAGER
    - ACT-HOUSEHOLD-MEMBER
  remove:
    - SB-FAMILY-DUPLICATE-MEMBER-REJECTED
unaffected:
  - id: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:f07a39642d85df69b3a432438604076b76af70aebadb995ae95e9601c4ed9e56
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-FAMILY-PET-RESTRICTIONS
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:7cb38e97316b489c3507fbbfaa456247122efb0c220d01fa0787024ce0ba9efe
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-QUIET-HOURS
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:ee95ec4d7f39f46d7ac741bb424984eab929dfd3ae4968791560f6de37fcad0f
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-ACCEPT-ACCESS-INVITATION
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:5d6d3a380233f8af29fa1123cb5d826315ac7161fa7f410b9510557039965088
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-DISABLE-MEMBER-ACCESS
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:39a4cdac86168482a1a1a2cdb7e6d0443de293110d29a23fc2a6d91647ab52f5
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-MANAGE-INVITATION
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:05454d9ba1eddb527901ff4b00f47d7f02e60be1543ba00838f42c32a09f5e29
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-REGISTER-PET
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:004a2cdf0e5d6371a6a491cab790e79ad12ba3a3b7563366f6b646f3ac743958
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-VIEW-MEMBER-DIRECTORY
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:d176dcfdbbfc80a27ec30322a6051462125b0c85b7f231a1ddc59ba96502d631
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:6b2abffcb7d53ec82da1f9f1f0ef2bc8dfe4ffd3fff37e45b0c9382b81f40e1a
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER-ACCESS
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:0070e81c6cc9c4e9bf23c261719710c20db7563eaf584782092918ca26137de7
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER-DIRECTORY
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:f93bcde0d68fc37932221b95b153b602d3a68ac3b72c119f0d277518a3c7de0f
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER-PROFILE
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:4f9eca4718b2c44620f39092dfda4752c728803b678fd3b138b1148ef16ea728
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER-ROLE
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:cc11a50db080d5fd2bbad00b3d42595ed9bac7b9201499da2c9afdff2e93f563
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-PET
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:16bebdff01978d3c6944ba1d53cd4eeca2decdce19ff5dec6974d5bd28aebea9
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-QUIET-HOURS
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:efacd6925174d1f7d7e6188b2f7f56d2cce6ed5dde3a359b8a97cce0c032270c
    cause-digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: FR-QUIET-HOURS
    cause: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    relationship: derived-from
    digest: sha256:f066713b613f29fb31f43a258d23dc894f7bf6cfe96135088d6e975013df702c
    cause-digest: sha256:02bcf9e53ed209f8dc97caaeed5cfcf48df10325ce8c2bf2fe0cc678ad750ee1
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: FR-WEB-SETTINGS-SURFACE
    cause: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    relationship: derived-from
    digest: sha256:ded16890d8ee378ace6a8f2e67f815920b569ec20eef0904e177614a0eecb44d
    cause-digest: sha256:02bcf9e53ed209f8dc97caaeed5cfcf48df10325ce8c2bf2fe0cc678ad750ee1
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: FR-WEB-SETTINGS-SURFACE
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: derived-from
    digest: sha256:ded16890d8ee378ace6a8f2e67f815920b569ec20eef0904e177614a0eecb44d
    cause-digest: sha256:da7f2e44fa00c1af820d79b2dfba0ba19525a82ba5be8f73a40bc1d2b5781b11
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-DISABLE-MEMBER-ACCESS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:39a4cdac86168482a1a1a2cdb7e6d0443de293110d29a23fc2a6d91647ab52f5
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-MANAGE-INVITATION
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:05454d9ba1eddb527901ff4b00f47d7f02e60be1543ba00838f42c32a09f5e29
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-REGISTER-PET
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:004a2cdf0e5d6371a6a491cab790e79ad12ba3a3b7563366f6b646f3ac743958
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-DETAILS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:4ed13604441fd44421053bbaade7588c848f47f76f50c7bdd458cb9988e0fe87
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-NON-MANAGER-OWN-ROLE-REJECTED
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:6141bc59beaf083a4e44610a6a1b4dcf9e1ab7d9d43eed98a174b7b6b4e93a32
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-NON-MANAGER-UPDATE-REJECTED
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:712385fedaad18d8958e6244613d027090b275873f8e50aa212336b9ff96cbf8
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-REPLACE-ACCESS-INVITATION
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:8fdbc1b1e4cec734fe76d174cc65cbc4ebdd198fdd1c7247cefd4598ed2df77b
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-REVOKE-ACCESS-INVITATION
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:00bee891da3ca28a5bad85eb473169ad6e029a02610a341fdb06497284c01eef
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MEMBER-UNKNOWN-HOUSEHOLD-REJECTED
    cause: BR-FAMILY-PERSON-UNIQUE-IN-HOUSEHOLD
    relationship: illustrates
    digest: sha256:c42ef6ffc1ecaf310c032100e99162d5e931036e861a9b8be02eb6c2066d499a
    cause-digest: sha256:9f6b5cdd233bb934c0fb71ef999c5d0e108ba1882cd9b2fe931d6b4206028349
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MEMBER-ADDED
    cause: UC-FAMILY-ADD-MEMBER
    relationship: illustrates
    digest: sha256:44f4ed434788ee330be3c8683ac1bac5de71d21a8de1a7cc713a93407bf01279
    cause-digest: sha256:f3c262cebc23ed2a85198a8416af437500e5fbd04f3282220ed44f8dd0c7a718
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-QUIET-HOURS-EXCEPTION
    cause: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    relationship: illustrates
    digest: sha256:0933383aac109eb5d634d3650c566bd4ddbb9967a568d24dec415d3c6e7d4d09
    cause-digest: sha256:02bcf9e53ed209f8dc97caaeed5cfcf48df10325ce8c2bf2fe0cc678ad750ee1
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MANAGER-UPDATES-MEMBER
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: illustrates
    digest: sha256:bb4775801d4e1c3dd9c4e44799d2e527d5ef1234d96ca3a0c4150223e5d1c7f1
    cause-digest: sha256:da7f2e44fa00c1af820d79b2dfba0ba19525a82ba5be8f73a40bc1d2b5781b11
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-DETAILS
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: illustrates
    digest: sha256:4ed13604441fd44421053bbaade7588c848f47f76f50c7bdd458cb9988e0fe87
    cause-digest: sha256:da7f2e44fa00c1af820d79b2dfba0ba19525a82ba5be8f73a40bc1d2b5781b11
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-PROFILE
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: illustrates
    digest: sha256:3da1acb0e59ff82769e4a1e2fb2ec20b48c1634627b17e53d44f7890b3b51e70
    cause-digest: sha256:da7f2e44fa00c1af820d79b2dfba0ba19525a82ba5be8f73a40bc1d2b5781b11
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:4d576c74aa6e503f069c0d2ad310b84cd7493c660e23e9b8aaa0bcfd56b0aa89
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-DISABLE-MEMBER-ACCESS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:39a4cdac86168482a1a1a2cdb7e6d0443de293110d29a23fc2a6d91647ab52f5
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-MANAGE-INVITATION
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:05454d9ba1eddb527901ff4b00f47d7f02e60be1543ba00838f42c32a09f5e29
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-REGISTER-PET
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:004a2cdf0e5d6371a6a491cab790e79ad12ba3a3b7563366f6b646f3ac743958
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-AREAS-CLOSE-OWNERSHIP-GAPS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:205e4a10523c547486d210c134dc7a04698ed9425014196fca1a28e98e287004
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-ASK-THE-AGENTS-IN-PRIVATE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:5dc0c036f58c2449f2bbc8cb8788929caf8f1a8940985ea4a69f65a431fbacd3
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-ASSETS-KEEP-HOUSEHOLD-READY
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:6fd8373e879872566c89e4f9293259db837f24d9ea291e123eb15cff6472436c
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1d019646645fc9bb9285fef03baf726155e9eb2e07d35333fbaf574b47148ef5
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-CHAT-REVIEW-HOUSEHOLD-ACTION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:cc051616772ab0c518ccd3c36571a4f712f9c9fcdfc00c822341c4f61a444435
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-FAMILY-ASK-THE-PAPERWORK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:64f3272eaa377049bcbb47a3a524735a0ca576e774cc32b106ed236ea1f01e89
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-FAMILY-PLAN-FROM-THE-GROUP
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:83d578f5bb9dbc99f30b52c4470d2828e18ab92215350a50bb9781fb9e6e88fc
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-FAMILY-SHOP-FROM-THE-GROUP
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a91b2146c9285db65918b221477d36fc2e8f4a7942e83d47e1539c87c305ae60
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-LISTS-REUSE-A-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:b6207a0738ce655272ca0575c950bc6a5b5fc830ca0e9dc116365b2e9eff73dc
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-MEALS-PLAN-THE-WEEK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1ca92afdde559b5b4dc74423673bace6d67c62a826e7474e5321f033cb15b887
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-PRODUCT-ONBOARD-HOUSEHOLD
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:f21d920d853e8f4ef84be73c179bc7bb861424fc0df11e49181e4c70461a1da0
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-PRODUCT-WHAT-MATTERS-TODAY
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:0141c11a6de8436467e7c0007acec5cd3b70927d7eae149b31b82f7cb685ad7f
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AGENDA-CREATE-FROM-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:8ba43cd0368e061374030bf6734f72e9c821a527aeb70bd817ff17560f3a9f86
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AGENDA-INSPECT-ENTRY
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:ac92a3c8cfc37de00f124952aba4d839dfa0b8a4b1b3f39a9ffcd7e7344724e2
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AGENDA-NAVIGATE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:27b7f4ebd25e3ca6b1236b8dc8caf2400a60011a10cdfe7873317a63228b970e
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:05e717460ce487da57b73fa705883e3046a9fa84a8490f2e2a25a327e9c4403b
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-ADD-SUPPORT
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:33c7ceb949c5fb0ec239143d3f78f406245045e32953d10100025279c23f6d8a
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-ARCHIVE-AREA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:681951f191cf1ac34c65623ea3f324259d724272f4706814c55e8b3e266b06d2
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-ASSIGN-OWNER
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:bcf0319631469de361b3c6f5092def082b6325947f0699a52b49d47460e0c529
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-CHANGE-AREA-COLOR
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:b95fbe07a9dbe2fcf679b7e01dd0c2465f8ef9e5dd1868c3a65983930ab8f613
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-CREATE-AREA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:fb92ab357fb4b145cdc7655ac757f8100e1490424d08d1b77710c10f7815a3c6
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-CREATE-WORK-FROM-AREA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:93188716d7c460d79f684d3840b0b65e64602afc0838f7979171f351da423fc2
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-REMOVE-SUPPORT
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:72739ad9f6fa2c61e4781da30ce179fec4aaad77ca67d2c0b91c1cf2d96f96d4
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-RENAME-AREA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1df8637116f2bd1b1e931bd3522e67be9daf866d0878b55bde7c695bc401b8a5
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-RESTORE-AREA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:fa30eeb098c125ff48141e95d99a736c33d792569c2f062eb4768491f9bf619e
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-REVIEW-OWNERSHIP
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:bf641773cb1723b92c2eb3e20bfebb013ee1be7d3722c06df94cc97e56cc69a0
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASK-ABOUT-THE-HOME
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:28bd4c5ef7012ce4833478d8f3b6b8d114f0565b010dae01cafd03a54ae2fb0e
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASK-WHAT-THE-FAMILY-KNOWS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:877fbfd4ac011bd2bfae2f66a10469698da264f938c567879ff27a7d72c5735a
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASSETS-ARCHIVE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:c648445443bab21c8d35f67ef5d961478fe636c37ed7b7fc8fbb7d4007193c8b
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASSETS-COMPLETE-OBLIGATION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:d04e414ea5a1a70b050d8c5e1a42e0d56dc610f79e602a827ce18ecbe2a3bbe5
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASSETS-MANAGE-OBLIGATION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:9db6f4ab6a7706d3cde20a8de2d59f050d933357c2305236d295b1fb1d1683a7
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASSETS-REGISTER-AND-ORGANIZE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:47a81de28795ba9eb52e25f350e4d4da9b8227b9cae0947e8098c30348b2b94b
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASSETS-RESTORE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:903c70e3650f181b7cf1c480361bd04270afcdc64847bdbe2add302be095e97d
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-ASSETS-REVIEW-HOUSEHOLD-ASSETS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:05b5a4c5434549e01871a2fb52e282b19e76ca7841f6388b7c1faaeb3dce66f5
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:ee95ec4d7f39f46d7ac741bb424984eab929dfd3ae4968791560f6de37fcad0f
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-CANCEL-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a0babda5944e4b90fa9162e4aff282d0fe7e800540aa5ffcdc8094730680831d
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:f82e7624c6382d686e783e5ffb4f1e2a8c8931433974ed956ce2b2112df1d16f
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:3a3e5fa7533474185fbda7d556bb496ff71feb16302a5e219ff587eba5a386bc
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-EDIT-PLAN-DETAILS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:720ea4a65f794b9cc1b7700c96547f7ad8c88dbfa9dd90c61caa668b1fd619c4
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-MANAGE-SUBSCRIPTIONS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:168807f8eae8f0db7c05701e52809b736b80e8e6278a6c9154bbb83cae719517
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-RESCHEDULE-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-SCHEDULE-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-VIEW-EXTERNAL-CALENDAR-CONNECTIONS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:221ca53d592fd471ed20cb7de71e34f68dbe3d69d4e8190e4f6f3f4bc715a293
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CHAT-USE-CONVERSATIONS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:12e1a2b26668e20638db0d364e57ee0c210b5a26c23c99bab55fcbdd7e51f2c2
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CONTROL-HOME-DEVICE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:681da9459d7587186568cdf873128f503205e80b8917de3f23ec65654c39d00e
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CREATE-PERSONAL-AGENT
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:9cc00248d3af65af8f48bfed119b2c51a7d27684fbc1522a2f9c2624184d3c28
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-DOCUMENTS-ASK-QUESTION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-DOCUMENTS-CHOOSE-FOLDERS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:bb38666d7421fc95c7cda5e066725ec7f9a40aca80e718016bafd009a4a954c3
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-ACCEPT-ACCESS-INVITATION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:5d6d3a380233f8af29fa1123cb5d826315ac7161fa7f410b9510557039965088
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-VIEW-MEMBER-DIRECTORY
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:d176dcfdbbfc80a27ec30322a6051462125b0c85b7f231a1ddc59ba96502d631
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-GIVE-STANDING-PERMISSION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1b3c80a501219f0a43869fa5a67762856dd9d33037d12ad6f3a49c396704590a
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-GRANT-AGENT-ACCESS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:85d2c20df5790cec702e7b3d53b79f1af4a90df7c89eaebcbf6e5d91dec005d9
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-INBOX-CAPTURE-AND-REVIEW
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:086025b50df06e7fe7f9d718a4c0a50be13fcd52272261629b716a1d9ca97804
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-ADD-ITEM
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-ARCHIVE-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1b1904e7a6583bce2e708950e1b87060cdf5c7ac0ae7432036226211825a0cde
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-BROWSE-LISTS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a7fa4ea6d5c3f9883d8ac107767c30b803c6125916e499c3a53ec11556436e41
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-CREATE-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:82df9acf755674420aae2f412b71663853188987c855c12931e78c38a4db8f4d
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-DELETE-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:0c3a0dbbd19ff377fb4f71886f1ed876905cbf334a4906f34585c66da568ead0
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-MAKE-LIST-PRIVATE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:ac71fb9e5bdf4e64c753b3e4e4b59cc3fd39741a71b36e75f58e944c6581c4f3
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-OPEN-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:8e1a65110f288baa5f7fb827197590037cb9e7255c9cb1d61ac0c85d656cfa10
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-REMOVE-ITEM
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-REORDER-ITEMS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-RESTORE-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-SEE-ITEMS-IN-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-UPDATE-ITEM
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-LISTS-UPDATE-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:beeba258dbe3f6ba50f32647f6b064962b1f00a98e110f816e1f4f75f702b52a
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MANAGE-REMEMBERED-FACTS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:e1a0af6ec141b213cabb6c2c96b05e2b31f4875dfc6ebe7a104272f5f4eef3b2
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-APPLY-TEMPLATE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:2d62181e6fc6fe0dedc0d942713adf63104020c991ef3db8b32acc114d53ce66
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-COMPLETE-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:cdd6abb43d60048cf809ac6eb2da61b4fc8e473eb01b285de5a3de079fe494c8
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-COPY-PREVIOUS-WEEK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1afa37619a41616c6389f594c9cb4364ff6e6bdacc7c5744d3e15fbc0ae62ec6
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-CREATE-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:66ac90fb2f2596dc8da7299347b9a99411dfe406c769f49eeb2d5a0f409b15bd
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-CREATE-TEMPLATE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a815c4bccb4dbc71768fb42f3b5cac822eda8cc8ceb42580d152f01364c5d068
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-DERIVE-SHOPPING-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:303aa9be7ed639ffbf4f8e4d202984c84439d3ddc61c1facc3c10a00f5bafc7f
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-PROMOTE-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:fe738cea246516da5d266d1210e4604793b3a13075cd1abe501ce79beb5b1b72
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-SEE-MEALS-IN-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:08bdb9e168b619bde9e0966da74899d2f183db8ae80f1ee965546224c112d3d9
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-UPDATE-SLOT
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a659fa4c170ec938919501335736ec5ea87ea35c81cc207d793db62e5a6c9d74
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-UPDATE-TEMPLATE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:581e4601dd6ad2ad141fc08f86be5e68e97e87d62c79067db2c4b08994e20fa1
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-VIEW-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:3ef4f20651e6ffa416f797c98f3ed02aa81698cf7921d3102f4feaa6f347959b
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-RECIPES-BROWSE-LIBRARY
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:fbcff790cf18adf9b802721d066aafff3e01dcd239d62fb5ff197f8e629837e9
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-RECIPES-CREATE-RECIPE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:b1982c4e6063006dac46caf79a882dbb237450836e34795ea7dd1751b8ce02a8
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-RECIPES-DELETE-RECIPE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:47bb5bbb4aaa4ff7c6a788ca533d974aa3fa9561177752b8ca6dfc7c55ff8b56
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-RECIPES-MANAGE-INGREDIENTS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1aa4b2786d2d9f085881e2c21e1b3622f14f13f9ea52a1813f0a93e319712f00
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-RECIPES-UPDATE-RECIPE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:0fb0ec3cf0b3ef1ad1159d45b722e6be18e00d694f7290a93b9a29f5a26c27f5
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-RECIPES-VIEW-RECIPE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:b66dd0aeafaea8725a3204492555ff0a40f50dcd0067c1e2844992e41f5a7c91
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-SIGN-IN-WITH-OIDC
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:483a629d6945a913d3bb52965a46f8d9036b83d9a090db910fd7f792e3019867
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-STOP-AGENTS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:cbba32543ff83110de3f8d9d5473cff99c38a5e9b86b706fb05845f343504b6b
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-ASSIGN-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:df5b78218f38095e36b6ce8f465db2f20b5f5564a8788a4dbbe59b4175dad514
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-CANCEL-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:d053307faf2e779cab18860261edc220f47e4b5b8f658610c5212b77a3c2d8f1
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-CHANGE-DETAILS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:9fe5c76cb0065762692f1b03b9ed72bb537feab1df6fac54c4ae60d3e800d803
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-COMPLETE-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:b7276dd93c2b33856d6050504e7bdb80aa1cc860598b4f8e2e013422b69f9810
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-CREATE-ROUTINE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:bce1c21eeb9d127bc3eaf103c62553f15e7d61254c9c303cda4229fd82a89640
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-CREATE-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-DELETE-ROUTINE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a58c5e60469db9f04afd59eea3557e32fcdca535d7b0aa49b17f2b1d5817b951
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-PAUSE-ROUTINE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-RENAME-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:3256ba1303ff71c9bbcb9c1654f0f221edfbc9134214565bbe7c64e2fadea32e
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-RESCHEDULE-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:916912c4f36df9f666f5514b9dc88f1ed121af7603368b01068c442c3752f63e
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-RESUME-ROUTINE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:a1aa36e575fe8521b1c35ed525e537d2e9f34476dbffc6752270b4c442da0ea6
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-SEE-WORK-IN-AGENDA
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:f5569fbce071d60c16a1a0215d73ca800128b163b02db4723e93e7a3de549a89
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-UNASSIGN-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:291de3c6da21db6a3b4c2dc07ce32764213a20fd5a8b14211dd61088e815c5ed
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-UPDATE-ROUTINE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:98a3a56262d80553acf4ace63bae2760a64958a4e6198b0e8d4e3f702208e591
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-ASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-IMPORT-DOCUMENT
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:1b87a67550acb7156dca62908a38b7af727437eddcde1a0d85876ad986c4f4e0
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-WEB-MANAGE-SETTINGS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:7e168c902564d7bc6f54495ca764cc3cb6e7976fb327cba962a3176fad2ce07a
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-WEB-MOVE-BETWEEN-SURFACES
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: primary-actor
    digest: sha256:e7adb55bd3adfc47814fc7d124dd249e3284480ea0dcb269fc0e6d12ccf5b3bb
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-PRODUCT-ONBOARD-HOUSEHOLD
    cause: UC-FAMILY-ADD-MEMBER
    relationship: steps[].use-case
    digest: sha256:f21d920d853e8f4ef84be73c179bc7bb861424fc0df11e49181e4c70461a1da0
    cause-digest: sha256:f3c262cebc23ed2a85198a8416af437500e5fbd04f3282220ed44f8dd0c7a718
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: JRN-PRODUCT-ONBOARD-HOUSEHOLD
    cause: UC-FAMILY-CREATE-HOUSEHOLD
    relationship: steps[].use-case
    digest: sha256:f21d920d853e8f4ef84be73c179bc7bb861424fc0df11e49181e4c70461a1da0
    cause-digest: sha256:d6c3c3a149f917925a84f5782b243f061c71d54e946b0a0413bbb1902a62fb11
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CHANGE-AGENT-SKILL
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: supporting-actors
    digest: sha256:cabab6b91d33eb208b10057d378412c318211232e781485b53661799097321ab
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: supporting-actors
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-READ-SUBSCRIPTION-FEED
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: supporting-actors
    digest: sha256:a3d259a6f45d1d5df65401fe4a3704fb2769a6945104b1d117a2951907105b22
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-GIVE-NOTICE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: supporting-actors
    digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: supporting-actors
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-MEMBER-ACCESS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: transitions[].governed-by
    digest: sha256:269f3f6a625fafe2c95a6f09a5970ce14c74ce53cc82df7e9d9b6e6f7e6e3034
    cause-digest: sha256:b559b29c946a267df467b3fc87139518e275336309057743ed27072a4c96be2f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-AGENT-SKILL
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: transitions[].initiated-by
    digest: sha256:1c12c029051ca7b031669f6442a436c836baeefdc681572f295cd20a980d88ae
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-MEMBER-ACCESS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: transitions[].initiated-by
    digest: sha256:269f3f6a625fafe2c95a6f09a5970ce14c74ce53cc82df7e9d9b6e6f7e6e3034
    cause-digest: sha256:2b12345d06148d65a44319b22a1b34f2986212208aec7da8ab001286a5e50e4f
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-ASSET
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:81cc4efd987b4c4c1403e08c3d72eeb8063388b0bebb5cbe1170a339f68843dc
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-EXTERNAL-CALENDAR-CONNECTION
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:04f6d9502ca9d27cab5239ef3a179979ad42aa0a2b4cf67d11d87916f80ce7ec
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-FAMILY-ACTION-OFFER
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:68db3c3d98f1630d491762b711b99bf2c3dd45b9c4d93af7b56c0b3531a2eebd
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-INBOX-PROPOSAL
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:f80facee31e7c368cfc880494c1775b6a204ad77750288ef32805b3163719d4e
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-LIST
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:9bdff3763e9281f8aabe169bd3b49334d73def754f2a19677409ac7144513a8d
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-MEAL-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:c0be7a266a8674cb80283bef86c7c2a817f17faeefa6d12c0e28af9f714d96c9
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-MEMBER-ACCESS
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:269f3f6a625fafe2c95a6f09a5970ce14c74ce53cc82df7e9d9b6e6f7e6e3034
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-PLAN
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:72e5a3e4ad583d8faad55297332c8fc0fcfe7a9b5455d92d183573340ae8f586
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-ROUTINE
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: LC-TASK
    cause: ACT-HOUSEHOLD-MEMBER
    relationship: transitions[].initiated-by
    digest: sha256:06808e1becbd5246d9fb4c42fcdc4c2e837f292c73834d05b883a9b270ee0de7
    cause-digest: sha256:a6b0bcf2d9cd68b28c38b891eaef6de48318e15e1752dd8b28e59f0e28969eab
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-AGENDA-WEEK-STARTS-ON-HOUSEHOLD-FIRST-DAY
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:07bbb5ad779c66a8f0349ef52a91c6631c76d0496a8e55ee752c72f68cbed000
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-AREAS-ONE-HOUSEHOLD
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:91515f7d6b7fd63353017cdcb60be50936b5a7ab7ca31ad50a12ebfac3259808
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-AREAS-SAME-HOUSEHOLD-PEOPLE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:41928a2f064c528565e46acc98cf7ae03be0d0faf185e958e0917f16ed6f51e7
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-CALENDAR-PARTICIPANT-IN-HOUSEHOLD
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:f623ece46da14fa7a170c70b043953ba411e57fa85f5c4a040b1fff91cdcd645
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-CALENDAR-PLAN-BELONGS-TO-ONE-HOUSEHOLD
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:49a257891acf96132d3b06683a506f5d8bc0967daddbbbcb8e992dd9049d000f
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-FAMILY-HOUSEHOLD-NAME-REQUIRED
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:3504ade28734b53d8d9d302bc629955c1501531e1dfa0623647020b63ff1e435
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-MEALS-HOUSEHOLD-SCOPED-MEALS
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:ef16950ff7825bfa0a1af1d5492432640c6f8ab77987aa3bf0fd4b20ca6aaa26
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-MEALS-ONE-PLAN-PER-WEEK
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:79b515e0a731c9cccbf80f2561e44b2a485e421fafad348fb14da69c8af34163
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-MEALS-TEMPLATE-NAME-UNIQUE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:80e26b29a89dc804d1fa24bfd2d2c6a7a8a661ba3dbafd314aaaec18917f8d90
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-MEALS-WEEK-DEFINITION
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:96e848fe098b66954584cfe940defa059796b6349c8f7ef84f13792838a783e2
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-RECIPES-NAME-UNIQUE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:54fe88bd63ffb8100bf3dbb97bf05c0275a1dfcc89645b9659c013783a93e7a8
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: CON-PRODUCT-CURRENT-SCOPE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:a0d33bd4c999af299bd54a2f0e93693ed91c31a95278c5f3dac713b221bab11f
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: CON-PRODUCT-PHASED-ROADMAP
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:631aef50a933db5b096f88609b6029da3e2ff1f32c606d96b7a31c0ce9f5039b
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: QR-PRODUCT-TODAY-AT-A-GLANCE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:5de2ebf4d1b4d156a4c05bd53d8bb4aa3145206cf6ad9669f9aeb2a0f85ecb37
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-AREAS-REJECT-OUTSIDE-OWNER
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:940583d7d8d97fed26e4467dc3d25901000997b1ecbbe672caf6bbe2d5be7089
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-CALENDAR-SCHEDULE-PLAN-MINIMUM
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:6eca8e70d013bcaacfa9b6c4c7193fb1ce6c9edc78655c0fe5a856f7306c0a45
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-HOUSEHOLD-EMPTY-NAME-REJECTED
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:bf57d00fcf2852ff88ba981166339cbb2114e7bd2cf93d3a68f156db689f04b2
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MEMBER-UNKNOWN-HOUSEHOLD-REJECTED
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:c42ef6ffc1ecaf310c032100e99162d5e931036e861a9b8be02eb6c2066d499a
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-AGENDA-SCOPE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:ceeec597aea248359259463b13030ebd9226083ab75cbc8db1103b1d119e77b7
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-AREA
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:976ac0460848d3395277a844f2beb4d62e6a06214d77e3f34d399b9a3feaf74b
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-CALENDAR-SUBSCRIPTION
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:cedc0b1c2b89b20e16f3332e222c5db3aedd6c2ad530cb30a74e665f0ef72c83
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEAL-PLAN
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:8c7a85c9b75cec9a89206b938f18e09ff3ad0e373eef27c41e164c3068d4b886
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:6b2abffcb7d53ec82da1f9f1f0ef2bc8dfe4ffd3fff37e45b0c9382b81f40e1a
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-PET
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:16bebdff01978d3c6944ba1d53cd4eeca2decdce19ff5dec6974d5bd28aebea9
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-PLAN
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:a1ff0f3de21aac20325b367ed1898b3eb3688f97d6c3e0b60b798c724025b07b
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-RECIPE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:3c619b3dae05589a60edac9f0ed0b63a78a963b1070a73cb6c4c5b76e9a570b4
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-ROUTINE-SCOPE
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:11b499384d7b2303688eeae1346b8a8e24aea683853b3ef0652431c11a73bf4a
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-TELEGRAM-BOT-IDENTITY
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:04ec63cba2ff4a52b9856c217609d7196ef1a99758a64fc62bcd1ec466e7124f
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-TELEGRAM-FAMILY-GROUP
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:ef2d427deb7beebc69409a292cb9ae9181cf49ba4a4ad3668d45cdd460ba2c94
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AREAS-CREATE-AREA
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:fb92ab357fb4b145cdc7655ac757f8100e1490424d08d1b77710c10f7815a3c6
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:ee95ec4d7f39f46d7ac741bb424984eab929dfd3ae4968791560f6de37fcad0f
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-SCHEDULE-PLAN
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-MEALS-CREATE-PLAN
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:66ac90fb2f2596dc8da7299347b9a99411dfe406c769f49eeb2d5a0f409b15bd
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-TASKS-CREATE-TASK
    cause: TERM-HOUSEHOLD
    relationship: uses-terms
    digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    cause-digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-AGENDA-WEEK-STARTS-ON-HOUSEHOLD-FIRST-DAY
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:07bbb5ad779c66a8f0349ef52a91c6631c76d0496a8e55ee752c72f68cbed000
    cause-digest: sha256:f5760aa74cf857806210eed2e0602d0d05abdc550b0289c4b7943102c520dc1c
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-MEALS-WEEK-DEFINITION
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:96e848fe098b66954584cfe940defa059796b6349c8f7ef84f13792838a783e2
    cause-digest: sha256:f5760aa74cf857806210eed2e0602d0d05abdc550b0289c4b7943102c520dc1c
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: FR-WEB-SETTINGS-SURFACE
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:ded16890d8ee378ace6a8f2e67f815920b569ec20eef0904e177614a0eecb44d
    cause-digest: sha256:f5760aa74cf857806210eed2e0602d0d05abdc550b0289c4b7943102c520dc1c
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-QUIET-HOURS
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:efacd6925174d1f7d7e6188b2f7f56d2cce6ed5dde3a359b8a97cce0c032270c
    cause-digest: sha256:f5760aa74cf857806210eed2e0602d0d05abdc550b0289c4b7943102c520dc1c
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:ee95ec4d7f39f46d7ac741bb424984eab929dfd3ae4968791560f6de37fcad0f
    cause-digest: sha256:f5760aa74cf857806210eed2e0602d0d05abdc550b0289c4b7943102c520dc1c
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-WEB-MANAGE-SETTINGS
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:7e168c902564d7bc6f54495ca764cc3cb6e7976fb327cba962a3176fad2ce07a
    cause-digest: sha256:f5760aa74cf857806210eed2e0602d0d05abdc550b0289c4b7943102c520dc1c
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-AREAS-ANY-MEMBER-MANAGES
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:7e870cc6a5e1790125c236463a6f2178adc0b4a1b6a729a883261f3780a7043d
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:852e4e3aa073d3d0c1f941000663496a61aa13a88af4b840e03c44fe241bb1fc
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:f07a39642d85df69b3a432438604076b76af70aebadb995ae95e9601c4ed9e56
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-FAMILY-DIRECTORY-ORDER
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:ba044177544fe96f1ba1690c992c4b5ecdf6a8b0757f078b27094cf9661049d6
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-FAMILY-MANAGER-KEEPS-OWN-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:faa4e77941164ccae0e3a5ad45d8ba3ec3712a2d6b0179c8a4cbbb0352f41b1d
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: BR-FAMILY-MANAGER-MUST-BE-ADULT
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:d5d8ebae7a8a5a7d4eacf1d1f500c96cd68308f9cb9114ceb00a2d9c07d547f9
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: FR-CALENDAR-MANAGER-CONNECTION-SUMMARY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:68485dd5733226ed97dc953e8a162c841b24e9b4f62c763994ba13be1f6c7af7
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-CHAT-MANAGER-READS-CHILD
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:a9a275060e7f484dd01ec46fac0aa69fc19bd18dc0c618dfc0efe36f35caee6f
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MANAGER-UPDATES-MEMBER
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:bb4775801d4e1c3dd9c4e44799d2e527d5ef1234d96ca3a0c4150223e5d1c7f1
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-DETAILS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:4ed13604441fd44421053bbaade7588c848f47f76f50c7bdd458cb9988e0fe87
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-NON-MANAGER-OWN-ROLE-REJECTED
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:6141bc59beaf083a4e44610a6a1b4dcf9e1ab7d9d43eed98a174b7b6b4e93a32
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: SB-FAMILY-NON-MANAGER-UPDATE-REJECTED
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:712385fedaad18d8958e6244613d027090b275873f8e50aa212336b9ff96cbf8
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-FAMILY-ACTION-POLICY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:136e1da3da47ba2190860e19bf0b61c29eedb981edb8c18a6beba1d1ccb6cd3a
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:0070e81c6cc9c4e9bf23c261719710c20db7563eaf584782092918ca26137de7
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: TERM-MEMBER-DIRECTORY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:f93bcde0d68fc37932221b95b153b602d3a68ac3b72c119f0d277518a3c7de0f
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:4d576c74aa6e503f069c0d2ad310b84cd7493c660e23e9b8aaa0bcfd56b0aa89
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-DISABLE-MEMBER-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:39a4cdac86168482a1a1a2cdb7e6d0443de293110d29a23fc2a6d91647ab52f5
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
  - id: UC-FAMILY-VIEW-MEMBER-DIRECTORY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:d176dcfdbbfc80a27ec30322a6051462125b0c85b7f231a1ddc59ba96502d631
    cause-digest: sha256:f68f7d3f93d8b40927d44ce2c672892748250ac2b32bb8f15f8ee62e9c20e791
    reason: "It does not depend on relationships, the icon, the number of managers or the examples that change here."
---

## Problem

The only manager can give up the role and leave a household that nobody can administer. Most requirements of Family and access have only plain scenarios, which a test cannot cite. The model promises relationships between people that nothing uses, does not mention the icon of the household, and has an example that cannot happen: a person chooses the identity of another one.

## Intended Product Outcome

A household always has a manager who can enter, and is set up only once. The settings include the icon. Relationships between people are not part of the product. Each requirement has examples.

## Rationale

The owner approved the six points on 30 December 2026.

Two plain scenarios stay: the due dates of Assets in the time zone of the household, because that part of Assets is not built, and the one that says that no other area changes people, which the architecture tests check.

How a person leaves the household needs decisions of the owner (#664).

## Affected Product Areas

Household and Members, and access.

## Open Questions

None.

## Product Acceptance

- A test can cite an example for each of these points.

## Out of Scope

Removing people (#664).
