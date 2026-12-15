---
paths:
  - "docs/**"
---

# Specs and plans

`docs/superpowers/` keeps the written record of each piece of work, in English.

| Folder | File name | Content |
|---|---|---|
| `docs/superpowers/specs/` | `YYYY-MM-DD-<topic>-design.md` | What to build and why, agreed with the user before any code |
| `docs/superpowers/plans/` | `YYYY-MM-DD-<topic>.md` | How to build one spec, task by task |

- `<topic>` is kebab-case and the same in both files. The date is the day the file was written: `2026-12-10-exercise-knowledge-base-design.md` and `2026-12-11-exercise-knowledge-base.md`.
- A spec has these sections, in this order: Intent, Goals, Non-goals, Anti-goals, Constraints, Approaches (a table that marks the picked one), Decided with the user, Design, Left to the builder, Later phases.
- A spec keeps what the user decided ("Decided with the user") apart from the calls of the designer ("Design (calls made by the designer, open to correction)").
- A plan starts with Goal, Architecture, Tech Stack and the path of its spec. Then come Global Constraints, Review Focus, File Structure, the `### Task N` sections and Final verification.
- Each task lists its Files, its Interfaces (Produces and Consumes) and `- [ ]` steps. Backend tasks go test first: write the failing tests, run them, implement, run them again, commit.
- A deliberate shortcut is written inline as `(shortcut: <what to do when it stops being enough>)`.
- The v1 spec and plan were not updated after the work: the boxes of the plan are still unticked, and its File Structure shows the single project from before the split into layers. For the current structure, trust the code.
