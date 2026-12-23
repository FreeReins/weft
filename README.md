# Weft

**Self-hosted boards for ideas, work and projects, for one person or a whole team.**

Boards, lists and cards that stay fast as they grow, work from the keyboard, and update live for everyone looking at
the same board. Runs on your own server as one container, with its database inside.

> Weft is early: see the [roadmap](docs/developers/roadmap.md) for what works today and what is coming.

## Run it locally

With Docker or Podman, from this folder:

```sh
docker compose -f deploy/compose/compose.yaml up -d --build
```

Then open <http://localhost:8080>, or <https://localhost:8443> (Weft makes its own certificate, so the browser
asks you to accept it once). Everything Weft keeps lives in the `weft-data` volume.

## Develop

With the .NET 10 SDK and Podman or Docker:

```sh
scripts/dev.sh      # the app with hot reload, the page with live reload, a dev database in a container
scripts/check.sh    # build + tests
```

[CONTRIBUTING.md](.github/CONTRIBUTING.md) explains how the code is organized.

## License

[GPL v3](LICENSE).
