# Atualização do banco de dados Core

Antes de publicar a feature de contagem de audições, execute
`001_add_vinyl_listen_count.sql` no PostgreSQL da API Core (local e, quando for
publicar, na base de produção). O projeto não tem execução automática de
migrations. O script pode ser reaplicado e mantém os contadores existentes;
os discos anteriores à feature começam com zero audições.

## Contrato HTTP

As rotas exigem o token Bearer da aplicação. O usuário é obtido do token.

- `POST /api/vinyls/{guid}/listen` (sem body): registra uma audição, soma 1 de
  forma atômica e retorna o `VinylDto` atualizado (`listenCount` incluído).
  Retorna `404` se o disco não estiver ativo ou não pertencer ao usuário.
- `GET /api/vinyls/most-listened`: retorna até 5 LPs ativos do usuário com
  audições registradas, do maior contador para o menor; empates são ordenados
  por GUID. Se não houver audições, retorna `[]`.
- As consultas de vinil e de fotos incluem `listenCount`. Criação e edição
  continuam com seus DTOs anteriores, sem aceitar alteração do contador.

## Teste de integração

Para executar o teste de persistência e concorrência, defina
`THEBAND_TEST_POSTGRES` com a connection string de um PostgreSQL de testes e
execute `dotnet test TheBand.CoreTests`. O teste cria e remove um schema
isolado; sem a variável, ele é ignorado. Nunca aponte esse teste para produção.
