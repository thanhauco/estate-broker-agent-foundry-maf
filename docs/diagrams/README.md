# Diagrams

These diagrams are generated from the Mermaid source files (`.mmd`) using Mermaid CLI.

## Regenerate
From the repo root:

```bash
npx -y @mermaid-js/mermaid-cli@latest -i docs/diagrams/architecture-overview.mmd -o docs/diagrams/architecture-overview.png -b transparent
npx -y @mermaid-js/mermaid-cli@latest -i docs/diagrams/component-diagram.mmd -o docs/diagrams/component-diagram.png -b transparent
npx -y @mermaid-js/mermaid-cli@latest -i docs/diagrams/sequence-diagram.mmd -o docs/diagrams/sequence-diagram.png -b transparent
```
