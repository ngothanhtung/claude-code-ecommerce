# A simple, cross platform, modulith ecommerce system built on .NET Core [![Join the chat at https://gitter.im/simplcommerce/SimplCommerce](https://badges.gitter.im/simplcommerce/SimplCommerce.svg)](https://gitter.im/simplcommerce/SimplCommerce?utm_source=badge&utm_medium=badge&utm_campaign=pr-badge&utm_content=badge)
[![FOSSA Status](https://app.fossa.com/api/projects/git%2Bgithub.com%2Fsimplcommerce%2FSimplCommerce.svg?type=shield)](https://app.fossa.com/projects/git%2Bgithub.com%2Fsimplcommerce%2FSimplCommerce?ref=badge_shield)

## Architecture of this fork

Shared core modules plus two web hosts, each loading its modules from `modules.json`:

```
src/
  Core/        SimplCommerce.Infrastructure, SimplCommerce.Hosting, SimplCommerce.Migrations,
               Modules/SimplCommerce.Module.*             entities, services, events, templates
  BackOffice/  SimplCommerce.BackOfficeHost                JSON APIs + admin app (React, shadcn/ui)
               Modules/SimplCommerce.Module.*.BackOffice  API controllers
               backoffice-web/                            admin app source
  FrontStore/  SimplCommerce.FrontStoreWeb                 storefront (MVC + Razor themes)
               Modules/SimplCommerce.Module.*.FrontStore  MVC controllers, views, view components
               theme-src/                                 Tailwind sources of the Green Store / Fashion Store themes
deploy/        publish script, systemd units, Caddyfile for a Linux VPS
```

Both hosts share one PostgreSQL database and an uploaded-media folder, and keep their in-memory
configuration in sync through PostgreSQL `LISTEN/NOTIFY`. The layering rules are checked by
`test/SimplCommerce.ArchitectureTests`.

## Build Status
| Build server    | Platform       | Status      |
|-----------------|----------------|-------------|
| GitHub Actions  | Linux + PostgreSQL |[![Build and test](https://github.com/ngothanhtung/claude-code-ecommerce/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/ngothanhtung/claude-code-ecommerce/actions/workflows/build.yml) |

## Run locally

Requirements: .NET 11 SDK, PostgreSQL 15+ (with `unaccent`), Node 22 only to change the admin app or theme CSS.

```bash
docker run -d --name simpl-pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=simplcommerce -p 5432:5432 postgres:17
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Database=simplcommerce;Username=postgres;Password=postgres" --project src/Core/SimplCommerce.Migrations
dotnet build SimplCommerce.sln
dotnet run --project src/Core/SimplCommerce.Migrations           # creates the schema
dotnet run --project src/FrontStore/SimplCommerce.FrontStoreWeb  # https://localhost:7100
dotnet run --project src/BackOffice/SimplCommerce.BackOfficeHost # https://localhost:7200, admin@simplcommerce.com / 1qazZAQ!
```

Load sample data from the admin app (System > Dữ liệu mẫu). Full guide, including deployment to a
Linux VPS: [RUN.md](RUN.md) (Vietnamese).

## Technologies and frameworks used:

- ASP.NET Core 11, Entity Framework Core 11, PostgreSQL (Npgsql)
- ASP.NET Core Identity (cookie authentication)
- MediatR for domain events
- Storefront: Razor views, Tailwind CSS v4 themes
- Back office: React 19, Vite, shadcn/ui, TanStack Query, TanStack Table, react-hook-form + zod, zustand

## Docs

https://docs.simplcommerce.com/

## Roadmap

https://github.com/simplcommerce/SimplCommerce/wiki/Roadmap

## How to contribute

- Star this project on GitHub.
- Report bugs or suggest features by creating new issues or adding comments to issues
- Submit pull requests
- Spread the word by blogging about SimplCommerce or sharing it on social networks
- Donate to us

## Contributors

This project exists thanks to all the people who contribute.

<a href="https://github.com/simplcommerce/SimplCommerce/graphs/contributors"><img src="https://opencollective.com/simplcommerce/contributors.svg?width=890" title="contributors" alt="contributors" /></a>

## Backers

Love our work and help us continue our activities? [[Become a backer](https://opencollective.com/simplcommerce#backer)]

<a href="https://opencollective.com/simplcommerce#backers" target="_blank"><img src="https://opencollective.com/simplcommerce/backers.svg?width=890"></a>

## Sponsors

Become a sponsor and get your logo on our README on Github with a link to your site. [[Become a sponsor](https://opencollective.com/simplcommerce#sponsor)]

<a href="https://opencollective.com/simplcommerce/sponsor/0/website" target="_blank"><img src="https://opencollective.com/simplcommerce/sponsor/0/avatar.svg"></a>
<a href="https://opencollective.com/simplcommerce/sponsor/1/website" target="_blank"><img src="https://opencollective.com/simplcommerce/sponsor/1/avatar.svg"></a>
<a href="https://opencollective.com/simplcommerce/sponsor/2/website" target="_blank"><img src="https://opencollective.com/simplcommerce/sponsor/2/avatar.svg"></a>
<a href="https://opencollective.com/simplcommerce/sponsor/3/website" target="_blank"><img src="https://opencollective.com/simplcommerce/sponsor/3/avatar.svg"></a>
<a href="https://opencollective.com/simplcommerce/sponsor/4/website" target="_blank"><img src="https://opencollective.com/simplcommerce/sponsor/4/avatar.svg"></a>

## License

SimplCommerce is licensed under the Apache 2.0 license.


[![FOSSA Status](https://app.fossa.com/api/projects/git%2Bgithub.com%2Fsimplcommerce%2FSimplCommerce.svg?type=large)](https://app.fossa.com/projects/git%2Bgithub.com%2Fsimplcommerce%2FSimplCommerce?ref=badge_large)