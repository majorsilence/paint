# Project site

A [Jekyll](https://jekyllrb.com) site, published to <https://majorsilence.github.io/paint/> by the
[Pages workflow](../.github/workflows/pages.yml) whenever a push to `main` changes this folder. The
repository's **Settings > Pages** must have **GitHub Actions** as the source.

To build it locally with the image GitHub uses, from the root of the repository:

```bash
docker run --rm -v "$PWD:/github/workspace" -e GITHUB_WORKSPACE=/github/workspace \
  -e GITHUB_REPOSITORY=majorsilence/paint -e INPUT_SOURCE=docs -e INPUT_DESTINATION=docs/_site \
  ghcr.io/actions/jekyll-build-pages:v1.0.13
```

The links assume the site is served under `/paint/`.
