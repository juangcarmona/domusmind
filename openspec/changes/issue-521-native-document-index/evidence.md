# Verification of native document indexing

<!-- pdac-scope: none reason="The product obligation is cited in the spec delta. This page records the execution evidence." -->

- The PostgreSQL Documents integration verifies that an unadmitted revision is excluded, an ungranted member cannot retrieve it, a permitted reader resolves the exact admitted revision, and replacing the file closes the old revision.
- The full API host integration uploads an admitted PDF and receives a Knowledge result that cites its page. Removing the document closes search and purges the passage. The older-schema restore test still passes.
- The Platform integration verifies that extraction work is idempotent and invisible to the agent claim path.
- The production image ran with synthetic PDFs, separate databases, an isolated mount and the configured local embedding endpoint. Retrieval returned page citations. After a rebuild, the current admitted PDF returned and the deleted PDF stayed unavailable.
- The build flag defaults to off. This slice proves the direct Knowledge path. Existing product entry points migrate in #517.
