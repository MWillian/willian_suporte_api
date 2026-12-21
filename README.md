# WillianSuporte API

API da plataforma WillianSuporte, focada no gerenciamento de solicitações de serviço e na manutenção de um catálogo dinâmico de serviços para microcomputadores. Construída sob os princípios do Domain-Driven Design.

## Visão do Produto

Uma plataforma robusta e confiável para conectar clientes a serviços de manutenção, oferecendo rastreabilidade total de status para os clientes e uma operação centralizada e clara para os técnicos.

## Perfis de Acesso

* **Cliente:** Abre solicitações de serviço, acompanha o andamento via linha do tempo e consulta os serviços disponíveis no catálogo.
* **Técnico:** Controla o ciclo de vida das solicitações (aceite, atualização, finalização) e realiza a gestão integral do catálogo de serviços.

## Arquitetura e Segurança

A aplicação foi desenvolvida em camadas (Domain, Application, Infrastructure, Communication, API, Exception).

* **Autenticação e Autorização:** Autenticação robusta via JWT configurado para ciclo de vida curto, acompanhado de implementação completa de *Refresh Tokens* com rotação e revogação no banco de dados.
* **Segurança em Nível de Negócio:** Proteções contra BOLA (Broken Object Level Authorization) e BFLA (Broken Function Level Authorization) implementadas diretamente nas regras da camada de Domínio, garantindo que usuários só acessem e manipulem recursos que lhes pertencem ou competem ao seu cargo.
* **Defesa de Borda:** Middleware global de *Rate Limiting* com políticas segmentadas (ex: limitação estrita nas rotas de autenticação contra *brute-force*), além da configuração de cabeçalhos de segurança HTTP rigorosos (CSP, HSTS, X-Frame-Options, X-Content-Type-Options).
* **Background Jobs:** Implementação de um *Worker Service* rodando em segundo plano para a manutenção preventiva do banco de dados, realizando a limpeza periódica de *Refresh Tokens* expirados.
* **Observabilidade:** Configuração de logs estruturados utilizando Serilog, mantendo o registro monitorado de exceções globais e operações críticas no sistema.

## Funcionalidades em Destaque

* **Gestão de Solicitações de Serviço:** Ciclo de vida completo com validações de transição de status (Criada, Em Progresso, Finalizada, Cancelada, Rejeitada).
* **Histórico e Rastreabilidade:** Tabela de histórico imutável vinculada ao Domínio, gerando uma linha do tempo automática e segura a cada mudança de estado das solicitações.
* **Catálogo de Serviços Inteligente:** Endpoints de gerenciamento (CRUD) com visibilidade condicional baseada em perfil.

## Stack Tecnológica

* C# / .NET 10 / ASP.NET
* Entity Framework Core
* PostgreSQL
* Serilog (Structured Logging)

## Próximos Passos

A primeira fase do back-end, contemplando as regras de negócio core e o pilar de segurança, está concluída. Os próximos passos do ciclo de desenvolvimento incluem:

* Construção do front-end utilizando o framework Angular.
* Implementação de um módulo de integração com API de pagamentos.
* Finalização da containerização da aplicação utilizando Docker.
* Configuração e deploy em VPS com aquisição de domínio próprio.

## Banco de dados local

Em desenvolvimento, a API carrega o `.env` local automaticamente. O mesmo arquivo fornece as variáveis para o PostgreSQL no Docker Compose. Mantenha essas configurações locais no `.env`, não em `appsettings.Development.json`. O `.env` não deve ser usado em produção; nesse ambiente, configure variáveis de ambiente no serviço de hospedagem.

Copie o exemplo e substitua os valores de exemplo: defina uma senha para o banco, uma chave JWT aleatória com pelo menos 32 bytes e uma chave Resend válida para habilitar o envio de e-mails:

```powershell
Copy-Item .env.example .env
```

Inicie o PostgreSQL:

```powershell
docker compose up -d postgres
docker compose ps
```

Execute a API pelo perfil `https` do projeto para carregar `ASPNETCORE_ENVIRONMENT=Development` e ler o `.env`. Se iniciar sem um perfil, defina o ambiente explicitamente:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project .\WillianSuporteApi\WillianSuporteApi\WillianSuporte.Api.csproj
```

Para aplicar migrations:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update `
  --project .\WillianSuporteApi\WillianSuporte.Infrastructure\WillianSuporte.Infrastructure.csproj `
  --startup-project .\WillianSuporteApi\WillianSuporteApi\WillianSuporte.Api.csproj
```

`POSTGRES_*` é usado pela API local e pelo Compose. `Settings__Jwt__SigningKey`, `Resend__ApiKey`, `Frontend__BaseUrl` e `Cors__AllowedOrigins__*` são lidos pela API. Não commite o `.env`; o `.gitignore` exclui arquivos de ambiente locais e mantém apenas `.env.example` versionado.