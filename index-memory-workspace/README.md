# Poupe-app: índice do workspace

Documentação da estrutura do projeto e das mudanças feitas no backend. Comece por aqui.

| Documento | Para quê |
|---|---|
| [01-arquitetura.md](01-arquitetura.md) | Camadas (Domain, Application, Infra, Web), regras de dependência, árvore de pastas e modelo de dados |
| [02-mudancas.md](02-mudancas.md) | Tudo o que mudou no backend desde o clone, arquivo por arquivo, e por quê |
| [03-como-rodar.md](03-como-rodar.md) | Pré-requisitos, banco PostgreSQL, build, testes, como rodar a API e os comandos de migrations |
| [04-guia-de-continuidade.md](04-guia-de-continuidade.md) | Receita para criar uma nova funcionalidade nas 4 camadas e lista de próximos passos |
| [05-docker.md](05-docker.md) | Comandos do Docker para o PostgreSQL: subir, parar, logs, psql, backup e problemas comuns |

## Visão geral do repositório

```
Poupe-app/
├── index-memory-workspace/   ← esta documentação
├── poupe-app-back/           ← API .NET 10 em Clean Architecture (documentada aqui)
└── pupe-app-Front-end/       ← front-end (ainda não documentado)
```

## Estado atual (02/12/2026)

- O backend compila sem erros nem avisos: `dotnet build PoupeApp.slnx`.
- Os 49 testes automatizados passam: `dotnet test PoupeApp.slnx` (xUnit v3).
- Os pacotes estão com versões fixas em `Directory.Packages.props`, sem vulnerabilidades nem pacotes obsoletos.
- A API sobe e responde com Swagger em `http://localhost:5211/swagger`.
- O `dotnet ef` está instalado como ferramenta local e gera migrations. **Nenhuma migration foi criada ainda**: a primeira (`InitialCreate`) fica para você criar.
- Só a funcionalidade de **Categorias** está implementada de ponta a ponta (listar, obter por id, criar). Ela serve de modelo para as demais.
- As mudanças estão no *stage* do git (`git add`), mas **não foram commitadas** nem enviadas ao GitHub.
