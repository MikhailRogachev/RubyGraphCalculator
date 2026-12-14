# Documentation settings (`documentation/DOCS-CONFIG.md`)

Read this when `documentation/DOCS-CONFIG.md` doesn't exist yet (workflow step 1).

## Where it lives

`documentation/DOCS-CONFIG.md`: all documentation files, settings included, stay in
`documentation/`; only the index is the root `README.md`. Don't add a section to CLAUDE.md.

## How to create it

1. Explore first (workflow step 2) and pre-fill what the repository tells you.
   Known for this project: `documentation/` holds the user guide and its
   screenshots in `img/` (already linked from it) and `ui-spec.md`, the design
   spec; the root `README.md` is the documentation index.
2. Ask the user only what the code can't answer, in one message, at most four
   questions:
   - Who reads each part: end users (students), developers, agents?
   - Language of the docs (the UI itself is English, see `documentation/ui-spec.md`)?
   - Which layers are needed now (user guide, architecture, reference, how-to)?
   - Anything to exclude?
3. Show the filled file together with the plan (step 4).

## Template

```markdown
# Documentation settings

- Readers: user-guide.md → {students learning signals and spectra};
  architecture, reference, howto → {developers new to the project}
- Language: {en | ru}
- Location: README.md in the project root (index); everything else in documentation/
  (user-guide.md, img/, ui-spec.md, architecture.md, reference/, howto/)
- Layers: {user guide, architecture, reference, how-to} (drop what's not needed)
- Exclude: bin/, obj/, .vs/, TestResults/
- Last documented: {date}, commit {hash}
```

The "Last documented" line lets a later run update only what changed:
`git diff <hash> --stat -- '*.cs' '*.xaml'`.
