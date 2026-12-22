# Documentação da API - Referência de Endpoints

## Módulo: Autenticação (`/api/Auth`)

Este módulo gerencia o ciclo de vida da sessão do usuário, incluindo login, emissão de tokens JWT, rotação de *Refresh Tokens* baseada em *cookies* HTTP-Only e atualização de credenciais.

---

### 1. Realizar Login

Autentica o usuário e emite os tokens de acesso. O *Refresh Token* é retornado tanto no corpo da resposta quanto em um *cookie* seguro para facilitar a rotação.

* **Método:** `POST`
* **Rota:** `/api/Auth/login`
* **Autenticação:** Nenhuma (`AllowAnonymous`)
* **Rate Limit:** Aplicado (Política `auth`)

**Corpo da Requisição (JSON)**

```json
{
  "email": "usuario@email.com",
  "password": "SenhaSegura123!"
}

```

**Respostas Esperadas**

* `200 OK`: Login efetuado com sucesso.
* **Cabeçalhos da Resposta:** Define o cookie `refreshToken` (`HttpOnly`, `Secure`, `SameSite=Strict`).
* **Corpo:**
```json
{
  "name": "Nome do Usuário",
  "token": "eyJhbGciOiJIUzI1...",
  "refreshToken": "bfcfbde9-a868-..."
}

```




* `400 Bad Request`: Erro de validação nos campos enviados.
* `401 Unauthorized`: Credenciais (e-mail ou senha) incorretas.
* `422 Unprocessable Entity`: A conta ainda não teve o e-mail confirmado ou está inativa.

---

### 2. Confirmar E-mail de Cadastro

Confirma a conta usando o token recebido por e-mail. O link expira em 24 horas.

* **Método:** `POST`
* **Rota:** `/api/Auth/confirm-email`
* **Autenticação:** Nenhuma

```json
{ "token": "token-recebido-no-link" }
```

* `204 No Content`: E-mail confirmado; a pessoa já pode entrar.
* `404 / 422`: Token inexistente, expirado ou já utilizado.

---

### 3. Reenviar Confirmação de E-mail

* **Método:** `POST`
* **Rota:** `/api/Auth/resend-confirmation`
* **Autenticação:** Nenhuma

```json
{ "email": "usuario@email.com" }
```

Retorna sempre `200 OK` com uma mensagem genérica para não revelar se o e-mail está cadastrado. Um novo link invalida os links anteriores.

---

### 4. Atualizar Token (Refresh)

Gera um novo token JWT de acesso utilizando um *Refresh Token* válido armazenado nos cookies do navegador.

* **Método:** `POST`
* **Rota:** `/api/Auth/refresh`
* **Autenticação:** Nenhuma (validação feita via *cookie*)
* **Rate Limit:** Aplicado (Política `auth`)

**Cabeçalhos/Cookies da Requisição**

* Requer o envio do *cookie*: `refreshToken=<valor_do_token>`

**Corpo da Requisição**

* Vazio.

**Respostas Esperadas**

* `200 OK`: Novo token de acesso gerado com sucesso.
* **Cabeçalhos da Resposta:** Define um novo cookie `refreshToken` (rotação do token).
* **Corpo:**
```json
{
  "token": "eyJhbGciOiJIUzI1..."
}

```




* `400 Bad Request`: O *cookie* `refreshToken` não foi enviado na requisição.
* `401 Unauthorized`: O *Refresh Token* enviado expirou ou é inválido.

---

### 5. Realizar Logout

Revoga o *Refresh Token* atual no banco de dados e limpa os cookies da sessão do navegador.

* **Método:** `POST`
* **Rota:** `/api/Auth/logout`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Cabeçalhos/Cookies da Requisição**

* Requer o envio do *cookie*: `refreshToken=<valor_do_token>`

**Corpo da Requisição**

* Vazio.

**Respostas Esperadas**

* `204 No Content`: Logout realizado com sucesso.
* **Cabeçalhos da Resposta:** Remove o cookie `refreshToken`.


* `401 Unauthorized`: Usuário não autenticado ou *cookie* ausente.
* `400 / 422`: Erro no processamento ou invalidação do token no banco de dados.

---

### 6. Solicitar Alteração de Senha

Solicita a alteração da senha. A nova senha só é aplicada depois que a pessoa confirma o link enviado ao e-mail cadastrado; o link expira em 1 hora.

* **Método:** `PUT`
* **Rota:** `/api/Auth/update-password/me`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)
* **Rate Limit:** Aplicado (Política `auth`)

**Corpo da Requisição (JSON)**

```json
{
  "currentPassword": "SenhaAntiga123!",
  "newPassword": "NovaSenhaSegura456!",
  "confirmNewPassword": "NovaSenhaSegura456!"
}

```

**Respostas Esperadas**

* `202 Accepted`: Solicitação recebida; confirmação enviada por e-mail.
* `400 Bad Request`: Erro de validação nos campos.
* `401 Unauthorized`: Token JWT ausente ou expirado.

### 7. Confirmar Alteração de Senha

* **Método:** `POST`
* **Rota:** `/api/Auth/confirm-password-change`
* **Autenticação:** Nenhuma

```json
{ "token": "token-recebido-no-link" }
```

* `204 No Content`: Senha alterada; as sessões de atualização existentes são revogadas.
* `404 / 422`: Token inválido, expirado ou já utilizado.

---

### 8. Solicitar Alteração de E-mail

Exige a senha atual e envia um link de confirmação para o novo endereço. O e-mail da conta só muda após a confirmação.

* **Método:** `PUT`
* **Rota:** `/api/Auth/update-email/me`
* **Autenticação:** Requer Token JWT

```json
{
  "newEmail": "novo@email.com",
  "currentPassword": "SenhaAtual123!"
}
```

* `202 Accepted`: Solicitação recebida; confirmação enviada ao novo endereço.
* `409 Conflict`: O novo endereço já está cadastrado.
* `401 / 422`: Sessão inválida, senha atual incorreta ou dados inválidos.

### 9. Confirmar Alteração de E-mail

* **Método:** `POST`
* **Rota:** `/api/Auth/confirm-email-change`
* **Autenticação:** Nenhuma

```json
{ "token": "token-recebido-no-link" }
```

* `204 No Content`: E-mail atualizado.
* `404 / 422 / 409`: Token inválido, expirado ou novo endereço já cadastrado.

---

## Módulo: Usuários (`/api/User`)

Este módulo gerencia as contas de usuários da plataforma (Clientes e Técnicos/Admins). Contempla desde o registro público de novos clientes até o gerenciamento administrativo completo, seguindo as diretrizes de segurança BOLA (acessos `/me` restritos ao próprio usuário) e BFLA (acessos administrativos).

---

### 1. Criar Usuário (Registro)

Cria uma conta de cliente pendente de confirmação. O endpoint envia um link por e-mail e não autentica a pessoa automaticamente.

* **Método:** `POST`
* **Rota:** `/api/User`
* **Autenticação:** Nenhuma
* **Rate Limit:** Aplicado (Política `auth` - previne criação em massa/spam)

**Corpo da Requisição (JSON)**

```json
{
  "name": "Nome Completo",
  "email": "usuario@email.com",
  "password": "SenhaSegura123!"

```

**Respostas Esperadas**

* `202 Accepted`: Conta criada; a confirmação foi enviada ao e-mail informado.
* **Corpo:** Retorna nome, e-mail e indicação de que a confirmação é necessária. Tokens de acesso não são emitidos antes da confirmação.


Telefone, CPF e endereço são opcionais no cadastro. Se informar qualquer parte do endereço, deve informar todos os campos. CPF é exigido antes de criar uma solicitação de serviço.
* `400 Bad Request`: Erro de validação.
* `409 Conflict`: E-mail, telefone ou CPF já cadastrado.

---

### 2. Obter Meu Perfil

Retorna as informações da conta do próprio usuário que está realizando a requisição, baseado no Token JWT enviado.

* **Método:** `GET`
* **Rota:** `/api/User/me`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Corpo da Requisição**

* Vazio.

**Respostas Esperadas**

* `200 OK`: Retorna os dados do perfil do usuário.
* **Corpo:**
```json
{
  "id": "beed9cdc-1280...",
  "name": "Nome do Usuário",
  "email": "usuario@email.com",
  "phoneNumber": "11999999999",
  "role": "Cliente",
  "isActive": true
}

```




* `401 Unauthorized`: Token ausente ou inválido.
* `404 Not Found`: Usuário não encontrado no banco de dados.

---

### 3. Atualizar Meu Perfil

Atualiza parcialmente os dados da própria conta: campos omitidos são preservados. O e-mail não é alterado por esta rota; use o fluxo de alteração de e-mail em `/api/Auth`. Para limpar telefone, CPF ou endereço, envie `clearPhoneNumber`, `clearCpf` ou `clearAddress` como `true`. Um endereço já existente pode ser alterado campo a campo; para cadastrar um novo, informe todos os componentes.

* **Método:** `PUT`
* **Rota:** `/api/User/me`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Corpo da Requisição (JSON)**

```json
{
  "name": "Nome Atualizado"
}

```

**Respostas Esperadas**

* `200 OK`: Perfil atualizado com sucesso (retorna o DTO do usuário atualizado).
* `400 Bad Request`: Erro de validação nos campos informados.
* `401 Unauthorized`: Token ausente ou inválido.
* `404 Not Found`: Usuário não encontrado.

---

### 4. Desativar Minha Conta

Permite que o usuário autenticado inative sua própria conta no sistema. O registro não é apagado fisicamente (Soft Delete) para manter a integridade dos históricos de serviços.

* **Método:** `DELETE`
* **Rota:** `/api/User/me`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Corpo da Requisição**

* Vazio.

**Respostas Esperadas**

* `204 No Content`: Conta desativada com sucesso.
* `401 Unauthorized`: Token ausente ou inválido.
* `404 Not Found`: Usuário não encontrado.

---

### 5. Obter Usuário Específico (Administrador)

Busca os dados de qualquer usuário cadastrado no sistema informando o ID. Rota protegida por política de autorização.

* **Método:** `GET`
* **Rota:** `/api/User/{id}`
* **Autenticação:** Requer Token JWT com privilégio de Admin (`Policy: AdminAccess`)

**Parâmetros de Rota**

* `id` (GUID): O identificador único do usuário.

**Respostas Esperadas**

* `200 OK`: Retorna os dados do usuário.
* `401 / 403`: Falta de autenticação ou usuário autenticado não possui privilégio administrativo.
* `404 Not Found`: Usuário não encontrado.

---

### 6. Listar Usuários (Administrador)

Retorna uma lista paginada de todos os usuários do sistema, permitindo a aplicação de filtros (Nome, E-mail, Status, etc.).

* **Método:** `GET`
* **Rota:** `/api/User`
* **Autenticação:** Requer Token JWT com privilégio de Admin (`Policy: AdminAccess`)

**Parâmetros de Busca (Query Strings)**
*(Inferido com base em `UserFilters`)*

* `name` (string, opcional): Filtra por nome.
* `email` (string, opcional): Filtra por e-mail.
* `isActive` (bool, opcional): Filtra por status de ativação.
* `page` (int, padrão: 1): Número da página.
* `pageSize` (int, padrão: 20): Quantidade de registros por página.

**Respostas Esperadas**

* `200 OK`: Lista paginada retornada com sucesso.
* **Corpo:**
```json
{
  "items": [
    { "id": "...", "name": "Usuario 1", "email": "..." },
    { "id": "...", "name": "Usuario 2", "email": "..." }
  ],
  "totalRecords": 2,
  "currentPage": 1,
  "pageSize": 20
}

```




* `401 / 403`: Acesso negado (não autenticado ou sem permissão de Admin).

---

### 7. Desativar Usuário (Administrador)

Permite que um Administrador inative (bloqueie) a conta de qualquer usuário do sistema.

* **Método:** `PATCH`
* **Rota:** `/api/User/deactivate/{id}`
* **Autenticação:** Requer Token JWT com privilégio de Admin (`Policy: AdminAccess`)

**Parâmetros de Rota**

* `id` (GUID): O identificador único do usuário a ser desativado.

**Respostas Esperadas**

* `204 No Content`: Usuário desativado com sucesso.
* `401 / 403`: Acesso negado.
* `404 Not Found`: Usuário não encontrado.

---

### 8. Reativar Usuário (Administrador)

Permite que um Administrador reative uma conta de usuário previamente desativada.

* **Método:** `PATCH`
* **Rota:** `/api/User/activate/{id}`
* **Autenticação:** Requer Token JWT com privilégio de Admin (`Policy: AdminAccess`)

**Parâmetros de Rota**

* `id` (GUID): O identificador único do usuário a ser reativado.

**Respostas Esperadas**

* `204 No Content`: Usuário reativado com sucesso.
* `401 / 403`: Acesso negado.
* `404 Not Found`: Usuário não encontrado.

--- 


## Módulo: Catálogo de Serviços de Manutenção (`/api/MaintenanceServices`)

Este módulo é responsável pelo gerenciamento do catálogo de serviços oferecidos pela plataforma. **Clientes** têm acesso apenas aos serviços ativos. **Técnicos** podem consultar o catálogo completo (ativos e inativos) e gerenciar os serviços; administradores também podem consultar os inativos. Criação, edição, ativação, desativação e exclusão são registradas na auditoria do catálogo.

---

### 1. Listar Serviços de Manutenção

Retorna uma lista paginada do catálogo de serviços. Clientes recebem apenas serviços com status `isActive: true`; técnicos e administradores podem consultar ativos e inativos, aplicando os filtros desejados.

* **Método:** `GET`
* **Rota:** `/api/MaintenanceServices`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Parâmetros de Busca (Query Strings)**

* `name` (string, opcional): Busca parcial pelo nome do serviço.
* `price` (decimal, opcional): Filtra pelo preço exato.
* `isActive` (bool, opcional): Filtra por status (ignorado caso o usuário seja Cliente, forçando `true`).
* `category` (int, opcional): Filtra pela categoria do serviço (Enum).
* `page` (int, padrão: 1): Número da página.
* `pageSize` (int, padrão: 20): Quantidade de registros por página.
* `sortBy` / `sortDirection` (string): Ordenação padrão por `name` em `asc`.

**Respostas Esperadas**

* `200 OK`: Lista paginada retornada com sucesso.
* **Corpo:**
```json
{
  "items": [
    {
      "id": 1,
      "name": "Troca de Tela de Notebook",
      "description": "Substituição completa do display LCD/LED.",
      "price": 350.00,
      "category": 1,
      "isActive": true
    }
  ],
  "totalRecords": 1,
  "currentPage": 1,
  "pageSize": 20
}

```




* `401 Unauthorized`: Token ausente ou inválido.

---

### 2. Obter Serviço Específico por ID

Retorna os detalhes de um serviço de manutenção específico.

* **Método:** `GET`
* **Rota:** `/api/MaintenanceServices/{id}`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Parâmetros de Rota**

* `id` (int): O identificador único do serviço.

**Respostas Esperadas**

* `200 OK`: Retorna os dados do serviço.
* `401 Unauthorized`: Token ausente ou inválido.
* `404 Not Found`: Serviço não encontrado, **ou** o serviço está inativo e a requisição foi feita por um Cliente (proteção de dados).

---

### 3. Criar Novo Serviço (Restrito)

Adiciona um novo serviço de manutenção ao catálogo da plataforma. O serviço é criado ativado por padrão.

* **Método:** `POST`
* **Rota:** `/api/MaintenanceServices`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Corpo da Requisição (JSON)**

```json
{
  "name": "Formatação com Backup",
  "description": "Instalação limpa do SO preservando os arquivos do cliente.",
  "price": 150.00,
  "category": 2
}

```

**Respostas Esperadas**

* `201 Created`: Serviço criado com sucesso (retorna o objeto criado no corpo).
* `400 / 422`: Erro de validação (ex: preço negativo, nome muito curto).
* `403 Forbidden`: Acesso negado. O usuário não possui cargo de Técnico.
* `409 Conflict`: Já existe um serviço cadastrado com este nome.

---

### 4. Atualizar Serviço (Restrito)

Atualiza as informações de um serviço de manutenção existente. Técnicos e administradores podem executar a operação. Valida conflitos de nomenclatura ignorando o próprio registro.

* **Método:** `PUT`
* **Rota:** `/api/MaintenanceServices/{id}`
* **Autenticação:** Requer Token JWT com privilégio Técnico ou Administrador (`Policy: TechnicianOrAdmin`)

**Corpo da Requisição (JSON)**

```json
{
  "name": "Formatação com Backup",
  "description": "Nova descrição para o serviço.",
  "price": 180.00,
  "category": 2
}

```

**Respostas Esperadas**

* `200 OK`: Serviço atualizado com sucesso.
* `400 / 422`: Erro de validação nos campos informados.
* `403 Forbidden`: Acesso negado. O usuário não possui cargo de Técnico.
* `404 Not Found`: Serviço não encontrado no banco de dados.
* `409 Conflict`: O nome escolhido já está sendo utilizado por outro serviço.

---

### 5. Desativar Serviço (Restrito)

Inativa um serviço no catálogo. Ele deixará de ser visível para os Clientes, impedindo que novas solicitações sejam abertas com ele, mas mantém o histórico íntegro.

* **Método:** `PATCH`
* **Rota:** `/api/MaintenanceServices/{id}/deactivate`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Respostas Esperadas**

* `204 No Content`: Serviço desativado com sucesso.
* `400 Bad Request`: Serviço já se encontra desativado.
* `403 Forbidden`: Acesso negado.
* `404 Not Found`: Serviço não encontrado.

---

### 6. Reativar Serviço (Restrito)

Reativa um serviço previamente inativado no catálogo, tornando-o novamente visível e selecionável para os Clientes.

* **Método:** `PATCH`
* **Rota:** `/api/MaintenanceServices/{id}/reactivate`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Respostas Esperadas**

* `204 No Content`: Serviço reativado com sucesso.
* `400 Bad Request`: Serviço já se encontra ativo.
* `403 Forbidden`: Acesso negado.
* `404 Not Found`: Serviço não encontrado.

---

### 7. Excluir Serviço Permanentemente (Restrito)

Remove permanentemente o registro do catálogo (Hard Delete). *Nota: Idealmente recomendado apenas para serviços recém-criados por engano, preferindo-se a Desativação para serviços que já compõem histórico de ordens passadas.*

* **Método:** `DELETE`
* **Rota:** `/api/MaintenanceServices/{id}`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Respostas Esperadas**

* `204 No Content`: Serviço deletado com sucesso.
* `403 Forbidden`: Acesso negado.
* `404 Not Found`: Serviço não encontrado.

---


## Módulo: Solicitações de Serviço (`/api/ServiceRequest`)

Este módulo gerencia o coração da plataforma: o ciclo de vida das ordens de serviço de manutenção. Ele orquestra a comunicação entre Clientes (que abrem os chamados) e Técnicos (que assumem, diagnosticam e finalizam os serviços), garantindo o rastreio rigoroso do histórico de alterações.

---

### 1. Criar Solicitação de Serviço

Abre uma solicitação vinculada ao cliente autenticado e ao serviço ativo escolhido no catálogo. O CPF deve estar preenchido no perfil. Quando `requiresPickup` for `true`, informe também `pickupLogradouro`, `pickupNumero`, `pickupBairro`, `pickupCidade`, `pickupEstado` e `pickupCep`; esse endereço fica salvo como snapshot, sem depender de futuras alterações no perfil. O nome, categoria e preço do serviço escolhido também são armazenados como snapshot na solicitação.

* **Método:** `POST`
* **Rota:** `/api/ServiceRequest`
* **Autenticação:** Requer Token JWT de Cliente (`Policy: Client`)

**Corpo da Requisição (JSON)**

```json
{
  "serviceId": 1,
  "equipmentType": 1, 
  "brandModel": "Notebook Dell Inspiron 15",
  "reportedProblem": "A tela está piscando e o teclado parou de funcionar.",
  "requiresPickup": false
}

```

**Respostas Esperadas**

* `201 Created`: Serviço criado com sucesso. Retorna os dados da solicitação recém-gerada, incluindo o ID e o Número de Protocolo.
* `400 / 422`: Erro de validação (ex: tipo de equipamento inválido ou modelo em branco).
* `422 Unprocessable Entity`: O CPF precisa estar preenchido no perfil antes de abrir a solicitação.
* `401 Unauthorized`: Token ausente ou inválido.
* `409 Conflict`: Conflito na geração do protocolo (Raro).

---

### 2. Listar Minhas Solicitações (Cliente / Pessoal)

Clientes recebem exclusivamente as próprias solicitações. Técnicos recebem todas as solicitações abertas e aquelas relacionadas a eles (atribuídas ou rejeitadas por eles).

* **Método:** `GET`
* **Rota:** `/api/ServiceRequest`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Parâmetros de Busca (Query Strings)**

* `status` (int, opcional): Filtra pelo status (`0` Criada, `5` Aceita, `1` Em andamento, `2` Finalizada, `3` Cancelada, `4` Rejeitada).
* `protocol` (string, opcional): Busca pelo número do protocolo gerado.
* `createdAt` (date, opcional): Filtra pela data de abertura.
* `page` / `pageSize` (int): Controle de paginação (Padrão: 1 e 20).
* `sortBy` / `sortDirection`: Ordenação (Padrão: `createdAt` desc).

**Respostas Esperadas**

* `200 OK`: Lista paginada retornada com sucesso.
* `401 Unauthorized`: Token ausente ou inválido.

---

### 3. Obter Fila de Serviços em Aberto (Restrito)

Lista solicitações recém-criadas que ainda não foram atribuídas a nenhum técnico (`Created`, `TechnicianId` nulo). A listagem principal dos técnicos também inclui as solicitações abertas já aceitas ou em andamento e aquelas relacionadas ao técnico autenticado.

* **Método:** `GET`
* **Rota:** `/api/ServiceRequest/newly`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Parâmetros de Busca**

* Aceita os mesmos parâmetros de paginação e filtros da listagem padrão.

**Respostas Esperadas**

* `200 OK`: Lista de requisições na fila de triagem.
* `403 Forbidden`: Acesso negado. Apenas técnicos podem acessar a fila geral.

---

### 4. Obter Detalhes da Solicitação

Retorna os dados completos de uma ordem de serviço. Clientes só podem ler as próprias solicitações; técnicos podem ler solicitações abertas e as relacionadas a eles.

* **Método:** `GET`
* **Rota:** `/api/ServiceRequest/{id}`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Parâmetros de Rota**

* `id` (GUID): O identificador único da solicitação.

**Respostas Esperadas**

* `200 OK`: Retorna os dados completos, incluindo serviços atrelados, custos e técnico responsável.
* `404 Not Found`: Serviço não encontrado **ou** o serviço pertence a outro cliente (ocultação por segurança).

---

### 5. Atualizar Dados Técnicos (Orçamento) (Restrito)

Permite que o técnico responsável insira o diagnóstico e os valores de peças antes da aprovação do orçamento. Após a aprovação, os serviços e valores não podem ser alterados; após a finalização, nenhum dado técnico ou financeiro pode ser alterado.

* **Método:** `PUT`
* **Rota:** `/api/ServiceRequest/{id}`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Corpo da Requisição (JSON)**

```json
{
  "technicalDiagnosis": "Constatada oxidação na placa e rompimento do flat cable.",
  "partsCost": 230.50
}

```

**Respostas Esperadas**

* `200 OK`: Dados técnicos e financeiros atualizados com sucesso.
* `400 Bad Request`: Valores de custo negativos.
* `403 Forbidden`: Usuário não é técnico.
* `404 Not Found`: Solicitação não encontrada.
* `422 Unprocessable Entity`: Tentativa de alterar valores/serviços após aprovação ou dados de solicitação já finalizada.

---

### 6. Fluxo: Aceitar Solicitação (Restrito)

Técnico aceita uma solicitação aberta e fica vinculado a ela. Altera o status de `Criada` para `Aceita`; o serviço ainda não pode começar até o cliente aprovar o orçamento.

* **Método:** `PUT`
* **Rota:** `/api/ServiceRequest/{id}/accept`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Respostas Esperadas**

* `200 OK`: Solicitação aceita e status atualizado.
* `400 Bad Request`: Regra de negócio violada (ex: a solicitação não está mais `Criada` ou já foi atribuída).
* `404 Not Found`: Solicitação não encontrada.

---

### 7. Aprovar Orçamento (Cliente)

Após a aceitação do técnico e a preparação do orçamento, o cliente aprova a proposta. Essa operação registra data, IP e agente do cliente e altera o status de `Aceita` para `Em andamento`, liberando o início do serviço.

* **Método:** `PUT`
* **Rota:** `/api/ServiceRequest/{id}/approve-budget`
* **Autenticação:** Requer Token JWT do cliente proprietário da solicitação.

**Respostas Esperadas**

* `204 No Content`: Orçamento aprovado e serviço liberado para início.
* `400 / 422`: Solicitação não está aceita ou o diagnóstico obrigatório está ausente.
* `404 Not Found`: Solicitação não encontrada ou não pertence ao cliente autenticado.

---

### 8. Fluxo: Rejeitar Solicitação (Restrito)

Técnico rejeita uma solicitação ainda `Criada` e sem técnico atribuído.

* **Método:** `PUT`
* **Rota:** `/api/ServiceRequest/{id}/reject`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Respostas Esperadas**

* `200 OK`: Solicitação rejeitada e vinculada ao técnico que a rejeitou.
* `400 Bad Request`: A solicitação já foi aceita, atribuída ou encerrada.

---

### 9. Fluxo: Finalizar Serviço (Restrito)

Técnico conclui o trabalho executado no equipamento. A solicitação precisa estar `Em andamento`, o que só ocorre após a aprovação do orçamento pelo cliente.

* **Método:** `PUT`
* **Rota:** `/api/ServiceRequest/{id}/finish`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`)

**Respostas Esperadas**

* `200 OK`: Ordem de serviço finalizada.
* `400 Bad Request`: Regra de negócio violada (só é possível finalizar serviços em `Em andamento`).

---

### 10. Fluxo: Cancelar Serviço

O cliente pode cancelar quando a solicitação está `Criada` ou `Aceita`, antes do início do serviço. O técnico responsável pode cancelar quando está `Em andamento`. Solicitações finalizadas não podem ser canceladas.

* **Método:** `PUT`
* **Rota:** `/api/ServiceRequest/{id}/cancel`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Respostas Esperadas**

* `200 OK`: Solicitação cancelada.
* `400 Bad Request`: A solicitação não pode ser cancelada pelo ator ou no estágio atual.
* `404 Not Found`: Solicitação não encontrada ou pertencente a outro cliente.

---

### 11. Obter Linha do Tempo (Histórico / Timeline)

Recupera o histórico imutável de transições de status da solicitação, ideal para exibir um rastreador visual (estilo entrega de correios) para o cliente.

* **Método:** `GET`
* **Rota:** `/api/ServiceRequest/timeline/{serviceRequestId}`
* **Autenticação:** Requer Token JWT (`Authorization: Bearer <token>`)

**Respostas Esperadas**

* `200 OK`: Retorna um array cronológico contendo os registros de histórico.
* **Corpo:**
```json
[
  {
    "status": 0,
    "description": "Solicitação criada com sucesso.",
    "createdAt": "2024-05-20T10:00:00Z"
  },
  {
    "status": 5,
    "description": "Técnico aceitou a solicitação de serviço.",
    "createdAt": "2024-05-20T11:00:00Z"
  },
  {
    "status": 1,
    "description": "Cliente aprovou o orçamento eletronicamente.",
    "createdAt": "2024-05-20T11:30:00Z"
  }
]

```




* `404 Not Found`: Solicitação não encontrada ou não pertence ao usuário requerente.

---

### 12. Registrar Situação do Pagamento (Restrito)

Após a finalização, o técnico registra manualmente se o serviço foi pago. Se `isPaid` for `true`, informe também a forma de pagamento; o sistema gera e envia o recibo.

* **Método:** `PUT`
* **Rota:** `/api/ServiceRequest/{id}/payment`
* **Autenticação:** Requer Token JWT com privilégio Técnico (`Policy: Technician`); somente o técnico atribuído pode registrar o pagamento.

```json
{
  "isPaid": true,
  "paymentMethod": 0
}
```

`paymentMethod`: `0` = Pix, `1` = Cartão de crédito.

`isPaid: false` registra a situação como não paga e não aceita `paymentMethod`. Um pagamento registrado não pode ser revertido.