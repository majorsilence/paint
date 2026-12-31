# Project site

A [Jekyll](https://jekyllrb.com) site for GitHub Pages. To publish it, choose **Deploy from a branch** in
the repository's **Settings > Pages**, with the `main` branch and the `/docs` folder. After that, every
push to `main` updates it.

To build it locally with the image GitHub uses, from the root of the repository:

```bash
docker run --rm -v "$PWD:/github/workspace" -e GITHUB_WORKSPACE=/github/workspace \
  -e GITHUB_REPOSITORY=majorsilence/paint -e INPUT_SOURCE=docs -e INPUT_DESTINATION=docs/_site \
  ghcr.io/actions/jekyll-build-pages:v1.0.13
```

The links assume the site is served under `/paint/`.
