# Runs Jekyll, so that the PC needs no Ruby. The gem versions are pinned in Gemfile.lock.
FROM ruby:3.4.13-slim-bookworm

# Some gems compile native extensions.
RUN apt-get update \
    && apt-get install -y --no-install-recommends build-essential \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /site

COPY Gemfile Gemfile.lock ./
# Frozen: fail if the lock file doesn't match the Gemfile, instead of picking other versions.
RUN BUNDLE_FROZEN=true bundle install

ENTRYPOINT ["bundle", "exec", "jekyll"]
