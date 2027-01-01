---
id: CHG-PEOPLE-ACCESS
type: product-change
title: Leaving the household, recovering access and protecting managers
status: draft
base-revision: 'acf49dc3'
operations:
  add:
    - SB-FAMILY-MANAGER-ACCESS-PROTECTED
    - SB-FAMILY-MANAGER-ROLE-PROTECTED
    - SB-FAMILY-PERSON-LEAVES
    - SB-FAMILY-RECOVERY-ACCEPTED
    - SB-FAMILY-RECOVERY-INVITATION
    - SB-FAMILY-SOLE-MANAGER-RECOVERY
    - UC-FAMILY-LEAVE-HOUSEHOLD
    - UC-FAMILY-RECOVER-ACCESS
  modify:
    - ACT-HOUSEHOLD-MANAGER
    - BC-FAMILY
    - BR-FAMILY-KEEPS-A-MANAGER
    - BR-FAMILY-MANAGERS-ADMINISTER
    - BR-FAMILY-OWNS-HOUSEHOLD-STRUCTURE
    - FR-FAMILY-MANAGE-MEMBER-ACCESS
    - FR-FAMILY-UPDATE-MEMBER-DETAILS
    - LC-MEMBER-ACCESS
    - SB-FAMILY-DIRECTORY-ACTIONS
    - SB-FAMILY-MANAGER-DISABLES-ACCESS
    - SB-FAMILY-MANAGER-UPDATES-MEMBER
    - SB-FAMILY-REVOKE-ACCESS-INVITATION
    - TERM-MANAGER
    - UC-FAMILY-ACCEPT-ACCESS-INVITATION
    - UC-FAMILY-DISABLE-MEMBER-ACCESS
    - UC-FAMILY-MANAGE-INVITATION
    - UC-FAMILY-UPDATE-MEMBER-DETAILS
  remove: []
unaffected:
  - id: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:f07a39642d85df69b3a432438604076b76af70aebadb995ae95e9601c4ed9e56
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The existing rules for reading a child's information still apply."
  - id: BR-FAMILY-PERSON-UNIQUE-IN-HOUSEHOLD
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:9f6b5cdd233bb934c0fb71ef999c5d0e108ba1882cd9b2fe931d6b4206028349
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Departure and recovery preserve the person's unique household identity."
  - id: BR-FAMILY-PET-RESTRICTIONS
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:7cb38e97316b489c3507fbbfaa456247122efb0c220d01fa0787024ce0ba9efe
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Pets remain ineligible for application access."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The same household vocabulary applies to these actions."
  - id: BR-QUIET-HOURS
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The household's quiet hours still govern notices."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Asset ownership and household authority retain their existing boundaries."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The household remains the unit of ownership and access."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: BC-FAMILY
    relationship: applies-to
    digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Departure leaves shared work intact and recovery requires human action."
  - id: UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:ee95ec4d7f39f46d7ac741bb424984eab929dfd3ae4968791560f6de37fcad0f
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The adult's grant still requires current household authority."
  - id: UC-FAMILY-ADD-MEMBER
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:f3c262cebc23ed2a85198a8416af437500e5fbd04f3282220ed44f8dd0c7a718
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Adding a person still creates a unique record for the household."
  - id: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:02bcf9e53ed209f8dc97caaeed5cfcf48df10325ce8c2bf2fe0cc678ad750ee1
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Household settings still apply to everyone and managers control them."
  - id: UC-FAMILY-CREATE-HOUSEHOLD
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:d6c3c3a149f917925a84f5782b243f061c71d54e946b0a0413bbb1902a62fb11
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Initial setup still appoints the first manager only once."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Re-enabling a disabled account still uses the existing binding."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "First access still starts with an unbound person."
  - id: UC-FAMILY-REGISTER-PET
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:004a2cdf0e5d6371a6a491cab790e79ad12ba3a3b7563366f6b646f3ac743958
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Pet registration still follows the existing role restrictions."
  - id: UC-FAMILY-VIEW-MEMBER-DIRECTORY
    cause: BC-FAMILY
    relationship: bounded-context
    digest: sha256:d176dcfdbbfc80a27ec30322a6051462125b0c85b7f231a1ddc59ba96502d631
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The directory still shows the permissions of the current viewer."
  - id: SB-FAMILY-ACCEPT-ACCESS-INVITATION
    cause: LC-MEMBER-ACCESS
    relationship: covers-transition.lifecycle
    digest: sha256:1f4b4bbffcc58618f9514438d64e929520731cfd4ec3b9a142e92b398dfa8d28
    cause-digest: sha256:0df392185128a983bd8ef0ab20563727e02e5647e4b774bcea94b02e7a4b3118
    reason: "Acceptance still requires the invitation's verified email and an eligible account."
  - id: SB-FAMILY-MANAGER-ENABLES-ACCESS
    cause: LC-MEMBER-ACCESS
    relationship: covers-transition.lifecycle
    digest: sha256:a2eed462052385e1d70f25044088d9748cedfa6babdffd76210e70833fc92205
    cause-digest: sha256:0df392185128a983bd8ef0ab20563727e02e5647e4b774bcea94b02e7a4b3118
    reason: "Re-enabling a disabled account still uses the existing binding."
  - id: SB-FAMILY-MANAGER-PROVISIONS-ACCESS
    cause: LC-MEMBER-ACCESS
    relationship: covers-transition.lifecycle
    digest: sha256:0ef10ae6003bf66194ba59688b5d01866afa82e2689446f18ff19d2cb1efc21d
    cause-digest: sha256:0df392185128a983bd8ef0ab20563727e02e5647e4b774bcea94b02e7a4b3118
    reason: "First access still starts with an unbound person."
  - id: TERM-HOUSEHOLD
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The household remains the unit of ownership and access."
  - id: TERM-HOUSEHOLD-SETTINGS
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:f5760aa74cf857806210eed2e0602d0d05abdc550b0289c4b7943102c520dc1c
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Household settings still apply to everyone and managers control them."
  - id: TERM-MEMBER
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:6b2abffcb7d53ec82da1f9f1f0ef2bc8dfe4ffd3fff37e45b0c9382b81f40e1a
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Departure and recovery preserve the person's unique household identity."
  - id: TERM-MEMBER-ACCESS
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:0070e81c6cc9c4e9bf23c261719710c20db7563eaf584782092918ca26137de7
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The four ordinary access states retain their meanings."
  - id: TERM-MEMBER-DIRECTORY
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:f93bcde0d68fc37932221b95b153b602d3a68ac3b72c119f0d277518a3c7de0f
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The directory still shows the permissions of the current viewer."
  - id: TERM-MEMBER-PROFILE
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:4f9eca4718b2c44620f39092dfda4752c728803b678fd3b138b1148ef16ea728
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Profile edits still change personal details without changing sign-in authority."
  - id: TERM-MEMBER-ROLE
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:cc11a50db080d5fd2bbad00b3d42595ed9bac7b9201499da2c9afdff2e93f563
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The three person roles remain distinct from the manager designation."
  - id: TERM-PET
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:16bebdff01978d3c6944ba1d53cd4eeca2decdce19ff5dec6974d5bd28aebea9
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "Pets remain ineligible for application access."
  - id: TERM-QUIET-HOURS
    cause: BC-FAMILY
    relationship: defined-in
    digest: sha256:efacd6925174d1f7d7e6188b2f7f56d2cce6ed5dde3a359b8a97cce0c032270c
    cause-digest: sha256:f35c3081bed49f691be1f4afd9c92af8f1c258b996f82110ce5a0b2e41a810f9
    reason: "The household's quiet hours still govern notices."
  - id: FR-FAMILY-ADD-MEMBER
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: derived-from
    digest: sha256:e35569701cf8271897f123d720c066a2cc6f836a413a467a2f5b3cd04e02f42b
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Adding a person still creates a unique record for the household."
  - id: FR-FAMILY-HOUSEHOLD-SETTINGS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: derived-from
    digest: sha256:94e07897d583f80a43204e30bc80e09a1b30ded8bfd6e2530511fcf59a53f55f
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Household settings still apply to everyone and managers control them."
  - id: FR-FAMILY-REGISTER-PET
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: derived-from
    digest: sha256:6851c0ed8fbf051ffe8c879b515309b2190c095c1ff5de3f3506b1319a31cc33
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Pet registration still follows the existing role restrictions."
  - id: FR-FAMILY-IDENTITY-BOUNDARY
    cause: BR-FAMILY-OWNS-HOUSEHOLD-STRUCTURE
    relationship: derived-from
    digest: sha256:2640b3eb92bc77c3f26ae03223d98342397d54a6b56d89aa6af3dc5db488e3e0
    cause-digest: sha256:d1f7be039f4a1cb5c5601607b9e0c2f4cc642e5d2c30515b3afbdc0b9a593e34
    reason: "Household and Members still owns the roster and other areas use its references."
  - id: FR-OIDC-SIGN-IN-AND-BOOTSTRAP
    cause: UC-FAMILY-ACCEPT-ACCESS-INVITATION
    relationship: derived-from
    digest: sha256:3ab944362ab7ed19b3f89a6e8259795f6675fbcc42b42e9abd61b8ae5d090f7e
    cause-digest: sha256:a42460829f07875a9b95aeddcfb121ff29fe0c2ce29757f61fc483d4074acc86
    reason: "Sign-in still requires a current binding and enabled access."
  - id: FR-FAMILY-UPDATE-MEMBER-PROFILE
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: derived-from
    digest: sha256:9c2ca19313e0446941609fb7f2b8fec7622667b338ed59657bf185fc64f554a5
    cause-digest: sha256:909adee05f5046f5a478416904d0b2904938ec9a7f582d2f7d2908b8dfffc491
    reason: "Profile edits still change personal details without changing sign-in authority."
  - id: FR-WEB-SETTINGS-SURFACE
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: derived-from
    digest: sha256:3aaf630684930e72ccef6643f336272f7810deb628c516813e343d15b7e6e748
    cause-digest: sha256:909adee05f5046f5a478416904d0b2904938ec9a7f582d2f7d2908b8dfffc491
    reason: "The existing settings sections use the permissions of their owning use cases."
  - id: UC-FAMILY-ADD-MEMBER
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:f3c262cebc23ed2a85198a8416af437500e5fbd04f3282220ed44f8dd0c7a718
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Adding a person still creates a unique record for the household."
  - id: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:02bcf9e53ed209f8dc97caaeed5cfcf48df10325ce8c2bf2fe0cc678ad750ee1
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Household settings still apply to everyone and managers control them."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Re-enabling a disabled account still uses the existing binding."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "First access still starts with an unbound person."
  - id: UC-FAMILY-REGISTER-PET
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: governed-by
    digest: sha256:004a2cdf0e5d6371a6a491cab790e79ad12ba3a3b7563366f6b646f3ac743958
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Pet registration still follows the existing role restrictions."
  - id: SB-FAMILY-LAST-MANAGER-STAYS
    cause: BR-FAMILY-KEEPS-A-MANAGER
    relationship: illustrates
    digest: sha256:d7cd073adbab2ea2f55ba182b2c9010019afde13a4e28b5b8dde81b893a5d82c
    cause-digest: sha256:26132b3bbcdc3d16b22e6ec3b299b0dc1d8800454122ff3860d38c555d0047c4
    reason: "A pending invitation still cannot qualify a second manager for resignation."
  - id: SB-FAMILY-HOUSEHOLD-ICON
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:6dc220f140c1ccbc885dde07fa0fd433d4bbd4d502bb94c2d3dfca6e8596d201
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Managers still control the household icon."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-DETAILS
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:4ed13604441fd44421053bbaade7588c848f47f76f50c7bdd458cb9988e0fe87
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "People still control their own name and birth date."
  - id: SB-FAMILY-NON-MANAGER-ADD-REJECTED
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:e1660555192764bb8925b78639976f3076d4a03af7d77163b9a45eac411f150b
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Adding people and pets remains a manager action."
  - id: SB-FAMILY-NON-MANAGER-OWN-ROLE-REJECTED
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:6141bc59beaf083a4e44610a6a1b4dcf9e1ab7d9d43eed98a174b7b6b4e93a32
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "People without the designation still cannot change their own role."
  - id: SB-FAMILY-NON-MANAGER-UPDATE-REJECTED
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:712385fedaad18d8958e6244613d027090b275873f8e50aa212336b9ff96cbf8
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Editing someone else's details still requires a manager."
  - id: SB-FAMILY-REPLACE-ACCESS-INVITATION
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:8fdbc1b1e4cec734fe76d174cc65cbc4ebdd198fdd1c7247cefd4598ed2df77b
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Replacing a pending link preserves the intended person and email."
  - id: SB-FAMILY-SETTINGS-FOR-EVERYONE
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:ec0f08b383b2beb14d415dec8e57392447cf70705a03ca45fb6a19f9a1434aec
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Household settings still apply to everyone and managers control them."
  - id: SB-FAMILY-SETTINGS-NON-MANAGER-REJECTED
    cause: BR-FAMILY-MANAGERS-ADMINISTER
    relationship: illustrates
    digest: sha256:727bef7ee199e110fd1e0bd3e5711d168bec9b52cbdd05f9b0122eda5dcfff37
    cause-digest: sha256:17ae64c570caaf45ab53975fb33d2f5b6485c7b4848593e04f3961f78cec6bbb
    reason: "Household settings still apply to everyone and managers control them."
  - id: SB-FAMILY-WORK-KEEPS-PEOPLE
    cause: BR-FAMILY-OWNS-HOUSEHOLD-STRUCTURE
    relationship: illustrates
    digest: sha256:de1bc9b95945e9bbc693f955e883838f1107d44e475529b1850ab522b29d6288
    cause-digest: sha256:d1f7be039f4a1cb5c5601607b9e0c2f4cc642e5d2c30515b3afbdc0b9a593e34
    reason: "Household and Members still owns the roster and other areas use its references."
  - id: SB-FAMILY-ACCEPT-ACCESS-INVITATION
    cause: UC-FAMILY-ACCEPT-ACCESS-INVITATION
    relationship: illustrates
    digest: sha256:1f4b4bbffcc58618f9514438d64e929520731cfd4ec3b9a142e92b398dfa8d28
    cause-digest: sha256:a42460829f07875a9b95aeddcfb121ff29fe0c2ce29757f61fc483d4074acc86
    reason: "Acceptance still requires the invitation's verified email and an eligible account."
  - id: SB-FAMILY-INVITATION-OTHER-EMAIL-REJECTED
    cause: UC-FAMILY-ACCEPT-ACCESS-INVITATION
    relationship: illustrates
    digest: sha256:65f00b09247a7e73a93757d18d2087ecaea87982804c61fd542b9635629953a7
    cause-digest: sha256:a42460829f07875a9b95aeddcfb121ff29fe0c2ce29757f61fc483d4074acc86
    reason: "Acceptance still requires the invitation's verified email and an eligible account."
  - id: SB-FAMILY-MANAGER-KEEPS-OWN-ACCESS
    cause: UC-FAMILY-DISABLE-MEMBER-ACCESS
    relationship: illustrates
    digest: sha256:90918e54ec6c555f5a3dca12c05828899b82937f5c3fd9fdddacee5e7882f987
    cause-digest: sha256:4214372bc0052b8d5356afdad71b86538b8375d997b18e118447385e81f8986c
    reason: "The ordinary disable action still rejects a manager acting on their own access."
  - id: SB-FAMILY-REPLACE-ACCESS-INVITATION
    cause: UC-FAMILY-MANAGE-INVITATION
    relationship: illustrates
    digest: sha256:8fdbc1b1e4cec734fe76d174cc65cbc4ebdd198fdd1c7247cefd4598ed2df77b
    cause-digest: sha256:f9164f298d6771bdb691c299acaa177387b2362f0013f1d8af6dee0e9fd632a9
    reason: "Replacing a pending link preserves the intended person and email."
  - id: SB-FAMILY-LAST-MANAGER-STAYS
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: illustrates
    digest: sha256:d7cd073adbab2ea2f55ba182b2c9010019afde13a4e28b5b8dde81b893a5d82c
    cause-digest: sha256:909adee05f5046f5a478416904d0b2904938ec9a7f582d2f7d2908b8dfffc491
    reason: "A pending invitation still cannot qualify a second manager for resignation."
  - id: SB-FAMILY-MANAGER-UPDATES-PROFILE
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: illustrates
    digest: sha256:81ac09345452d2da9af67582118482ae2c2295cf43b5469d7d39a99233fd287f
    cause-digest: sha256:909adee05f5046f5a478416904d0b2904938ec9a7f582d2f7d2908b8dfffc491
    reason: "Profile edits still change personal details without changing sign-in authority."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-DETAILS
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: illustrates
    digest: sha256:4ed13604441fd44421053bbaade7588c848f47f76f50c7bdd458cb9988e0fe87
    cause-digest: sha256:909adee05f5046f5a478416904d0b2904938ec9a7f582d2f7d2908b8dfffc491
    reason: "People still control their own name and birth date."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-PROFILE
    cause: UC-FAMILY-UPDATE-MEMBER-DETAILS
    relationship: illustrates
    digest: sha256:3da1acb0e59ff82769e4a1e2fb2ec20b48c1634627b17e53d44f7890b3b51e70
    cause-digest: sha256:909adee05f5046f5a478416904d0b2904938ec9a7f582d2f7d2908b8dfffc491
    reason: "Profile edits still change personal details without changing sign-in authority."
  - id: UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:4d576c74aa6e503f069c0d2ad310b84cd7493c660e23e9b8aaa0bcfd56b0aa89
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "Managers still see connection status without calendar content."
  - id: UC-FAMILY-ADD-MEMBER
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:f3c262cebc23ed2a85198a8416af437500e5fbd04f3282220ed44f8dd0c7a718
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "Adding a person still creates a unique record for the household."
  - id: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:02bcf9e53ed209f8dc97caaeed5cfcf48df10325ce8c2bf2fe0cc678ad750ee1
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "Household settings still apply to everyone and managers control them."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "Re-enabling a disabled account still uses the existing binding."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "First access still starts with an unbound person."
  - id: UC-FAMILY-REGISTER-PET
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:004a2cdf0e5d6371a6a491cab790e79ad12ba3a3b7563366f6b646f3ac743958
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "Pet registration still follows the existing role restrictions."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:61634e1cf4675d54541c60fbcb19003612b84dd506277dc0b51edfc7cd8b8bbd
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "A manager still explicitly authorizes family publications."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: primary-actor
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "Pairing still requires a manager and verification of each participant."
  - id: UC-CHANGE-AGENT-SKILL
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: supporting-actors
    digest: sha256:cabab6b91d33eb208b10057d378412c318211232e781485b53661799097321ab
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "The manager's part in skill activation still follows the skill rules."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: supporting-actors
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "The family action policy still covers the same changes to shopping and plans."
  - id: LC-AGENT-SKILL
    cause: ACT-HOUSEHOLD-MANAGER
    relationship: transitions[].initiated-by
    digest: sha256:1c12c029051ca7b031669f6442a436c836baeefdc681572f295cd20a980d88ae
    cause-digest: sha256:3c27847b217f67278c6b2a33423050d30304e18d602d08eb6cd64651301bd02f
    reason: "The manager's part in skill activation still follows the skill rules."
  - id: BR-AREAS-ANY-MEMBER-MANAGES
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:7e870cc6a5e1790125c236463a6f2178adc0b4a1b6a729a883261f3780a7043d
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Area administration remains open to household members."
  - id: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:852e4e3aa073d3d0c1f941000663496a61aa13a88af4b840e03c44fe241bb1fc
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Each person still controls their own calendar connections."
  - id: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:f07a39642d85df69b3a432438604076b76af70aebadb995ae95e9601c4ed9e56
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The existing rules for reading a child's information still apply."
  - id: BR-FAMILY-CREATOR-IS-FIRST-MANAGER
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:69086167b3274ed9bc3b9713ded939c142d8fbe81c4755802687a37692d25a0a
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Initial setup still appoints the first manager only once."
  - id: BR-FAMILY-DIRECTORY-ORDER
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:ba044177544fe96f1ba1690c992c4b5ecdf6a8b0757f078b27094cf9661049d6
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The directory retains its ordering by role, designation and name."
  - id: BR-FAMILY-MANAGER-KEEPS-OWN-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:faa4e77941164ccae0e3a5ad45d8ba3ec3712a2d6b0179c8a4cbbb0352f41b1d
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The ordinary disable action still rejects a manager acting on their own access."
  - id: BR-FAMILY-MANAGER-MUST-BE-ADULT
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:d5d8ebae7a8a5a7d4eacf1d1f500c96cd68308f9cb9114ceb00a2d9c07d547f9
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Only adults qualify for the manager designation."
  - id: FR-CALENDAR-MANAGER-CONNECTION-SUMMARY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:97140d77a338baa02a094f3dede15fcbd83e68eabfa7679e6dfbbb4be30ebb4d
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Managers still see connection status without calendar content."
  - id: SB-CALENDAR-MANAGER-SEES-STATUS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:1906f279e5261c8a7cbfc676416e1f00d8d11f000affc786346e87f235248d83
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Managers still see connection status without calendar content."
  - id: SB-CHAT-MANAGER-READS-CHILD
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:a9a275060e7f484dd01ec46fac0aa69fc19bd18dc0c618dfc0efe36f35caee6f
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The existing rules for reading a child's information still apply."
  - id: SB-FAMILY-DIRECTORY-ORDER
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:977be5a75c432eca97e827e0f968f10f590b3e4e12ef7059fc12fb845b24f6e1
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The directory retains its ordering by role, designation and name."
  - id: SB-FAMILY-LAST-MANAGER-STAYS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:d7cd073adbab2ea2f55ba182b2c9010019afde13a4e28b5b8dde81b893a5d82c
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "A pending invitation still cannot qualify a second manager for resignation."
  - id: SB-FAMILY-MANAGER-KEEPS-OWN-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:90918e54ec6c555f5a3dca12c05828899b82937f5c3fd9fdddacee5e7882f987
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The ordinary disable action still rejects a manager acting on their own access."
  - id: SB-FAMILY-MANAGER-UPDATES-PROFILE
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:81ac09345452d2da9af67582118482ae2c2295cf43b5469d7d39a99233fd287f
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Profile edits still change personal details without changing sign-in authority."
  - id: SB-FAMILY-MEMBER-UPDATES-OWN-DETAILS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:4ed13604441fd44421053bbaade7588c848f47f76f50c7bdd458cb9988e0fe87
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "People still control their own name and birth date."
  - id: SB-FAMILY-NON-MANAGER-ADD-REJECTED
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:e1660555192764bb8925b78639976f3076d4a03af7d77163b9a45eac411f150b
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Adding people and pets remains a manager action."
  - id: SB-FAMILY-NON-MANAGER-OWN-ROLE-REJECTED
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:6141bc59beaf083a4e44610a6a1b4dcf9e1ab7d9d43eed98a174b7b6b4e93a32
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "People without the designation still cannot change their own role."
  - id: SB-FAMILY-NON-MANAGER-UPDATE-REJECTED
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:712385fedaad18d8958e6244613d027090b275873f8e50aa212336b9ff96cbf8
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Editing someone else's details still requires a manager."
  - id: SB-FAMILY-SET-UP-ONCE
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:e577aa2d6e5071c0aed15b33a3dbc4b9453dc70e5784dd74862c7daff05ba3a0
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Initial setup still appoints the first manager only once."
  - id: SB-FAMILY-SETTINGS-NON-MANAGER-REJECTED
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:727bef7ee199e110fd1e0bd3e5711d168bec9b52cbdd05f9b0122eda5dcfff37
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Household settings still apply to everyone and managers control them."
  - id: TERM-FAMILY-ACTION-POLICY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:9b080ddb9d4624fa89ec362adc5c4ab27640616bac0e805fcc41342ad01c677c
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The family action policy still covers the same changes to shopping and plans."
  - id: TERM-MEMBER-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:0070e81c6cc9c4e9bf23c261719710c20db7563eaf584782092918ca26137de7
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The four ordinary access states retain their meanings."
  - id: TERM-MEMBER-DIRECTORY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:f93bcde0d68fc37932221b95b153b602d3a68ac3b72c119f0d277518a3c7de0f
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The directory still shows the permissions of the current viewer."
  - id: UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:4d576c74aa6e503f069c0d2ad310b84cd7493c660e23e9b8aaa0bcfd56b0aa89
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Managers still see connection status without calendar content."
  - id: UC-FAMILY-ENABLE-MEMBER-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:9b11a6d17c359c8d206298a4e0e760012b71bcbd67c248cf56f6db7d32134bd3
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "Re-enabling a disabled account still uses the existing binding."
  - id: UC-FAMILY-PROVISION-MEMBER-ACCESS
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:1eddf2b7a223190aeaecb11ca414ea41cfd8db45eaf8603632e567d7eb80e927
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "First access still starts with an unbound person."
  - id: UC-FAMILY-VIEW-MEMBER-DIRECTORY
    cause: TERM-MANAGER
    relationship: uses-terms
    digest: sha256:d176dcfdbbfc80a27ec30322a6051462125b0c85b7f231a1ddc59ba96502d631
    cause-digest: sha256:27c40453f8c0f637a8fb21c60780312bf6e480cb38063ffd7fd5ad6ae4de37b0
    reason: "The directory still shows the permissions of the current viewer."
  - id: FR-FAMILY-MEMBER-DIRECTORY
    cause: SB-FAMILY-DIRECTORY-ACTIONS
    relationship: verification[].scenario-ref
    digest: sha256:6eacb1986f1af75371d26117e534f1e8d4d2fb69f2c72e680e637b416cdb2215
    cause-digest: sha256:2406f281a19d51cee65573ebff082e0b4f99d5d5f6019a1a4aa382f98e5b7f20
    reason: "The directory still shows the permissions of the current viewer."
  - id: FR-OIDC-SIGN-IN-AND-BOOTSTRAP
    cause: SB-FAMILY-MANAGER-DISABLES-ACCESS
    relationship: verification[].scenario-ref
    digest: sha256:3ab944362ab7ed19b3f89a6e8259795f6675fbcc42b42e9abd61b8ae5d090f7e
    cause-digest: sha256:5bb0ff60eb66903c79a68d8df8147a73b3adc0888885b6c3b75a97d56f1d14fb
    reason: "Sign-in still requires a current binding and enabled access."
---

## Problem

The household rules allow removal without saying what happens to the person’s history (#664). A lost sign-in account leaves the person bound to an account they cannot use (#737). The rules let one manager take away another’s designation or access (#738).

## Intended Product Outcome

A family can record a departure without losing records or widening access to private information. A person can return to their own record with a replacement account. Each manager controls their own resignation.

## Rationale

The owner’s decisions of 1 January 2027 distinguish a person’s place in the family’s history from the account they use today. A family needs a way back in even when its only manager loses that account.

## Affected Product Areas

Household and Members, sign-in invitations, notices to adults and manager authority.

## Open Questions

- Should people also be able to leave on their own, or should only a manager record their departure? I recommend letting them leave on their own so they can end their access when they choose. Managers still have to meet the resignation rule.
- Should the old account stop working when the invitation is sent or when the new account accepts it? I recommend blocking it as soon as the invitation is sent so someone who finds the old account cannot use it while the invitation is pending.
- In a serious case, should the operator help the family reach an agreement or be able to suspend a manager’s access temporarily? I recommend allowing temporary suspension when another manager can still enter, so the family can stop misuse without losing its last manager.

## Product Acceptance

- Mira leaves. Her name remains on finished work, her pending work stays and her private conversation stays private.
- Nora loses her account. The other adults hear about the new invitation. After acceptance only the replacement account opens her record. When Nora is the sole manager, the operator sends the invitation.
- Rina cannot remove Emil’s designation or access. Emil can resign while Rina can enter. A pending invitation alone does not let the last active manager resign. The operator intervenes in serious cases.

## Out of Scope

Pet removal policy, provider password recovery, changes to privacy rules, implementation and deployment.
