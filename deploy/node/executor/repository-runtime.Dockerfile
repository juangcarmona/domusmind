FROM node:24-bookworm-slim@sha256:f3690d9da7fcdea20facb2f14f08cbd0f6e442164d8b4bae44f11e850597b48f

# NativeAOT SHA-256 needs the system OpenSSL runtime; Node's bundled crypto does not supply it.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends libssl3=3.0.22-1~deb12u2 \
    && rm -rf /var/lib/apt/lists/*
