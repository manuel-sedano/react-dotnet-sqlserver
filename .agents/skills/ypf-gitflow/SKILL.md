---
name: ypf-gitflow
description: Apply YPF branching, release, environment and rollback guidance when planning repository changes, PRs or deployments.
---
# Gitflow guidance

Source: supplied YPF Lineamientos Generales, pages 8–11, branching and workflow section. This is a summary for agents, not a replacement for the corporate release process.

- Keep `main`/`master` as the production baseline, protected and updated by pull request following the authorized release process.
- Start `features/*` from the stable baseline for evolutions; use `releases/*` to prepare a release, `bugfix/*` for release corrections, and `hotfix/*` for urgent production corrections. Avoid adding new features to a release branch. Tag deployed releases.
- Use DEV for development branches; TST/QA and UAT for approved release-related validation; production deployments require the corresponding approvals and tested artifacts. Follow the repository owner's actual branch protection and deployment procedure.
- For rollback, assess application/database compatibility, preserve data, prepare explicit rollback scripts when needed, and restore the last approved artifact rather than rewriting history. Never change production or RTDB without approval.
- Use concise lowercase branch descriptions without spaces or accents, and do not invent an incident number or release approval.
