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

## Audições de CDs e fitas K7

Antes de publicar a API com os contadores de CD e K7, execute
`002_add_cd_cassette_listen_count.sql` no PostgreSQL Core. Ele preserva os
registros existentes e inicia os contadores de CDs e fitas antigas em zero.
Pode ser reaplicado sem zerar os contadores. Se o script de vinil ainda não
foi aplicado, execute `001_add_vinyl_listen_count.sql` primeiro.

As rotas seguem o mesmo contrato de vinil, com autenticação Bearer:

- `POST /api/cds/{guid}/listen` e `POST /api/cassettes/{guid}/listen`: incrementam
  uma audição atomicamente e retornam o DTO atualizado, ou `404` quando o
  registro não está ativo ou não pertence ao usuário.
- `GET /api/cds/most-listened` e `GET /api/cassettes/most-listened`: até cinco
  itens ativos com audições, em ordem decrescente de contador e GUID em caso
  de empate. Retornam `[]` quando não há audições.
- As consultas e o backup incluem `ListenCount`; editar os dados do álbum
  não modifica o contador.

## Álbum aleatório

- `GET /api/albums/random`: sorteia um item ativo da coleção autenticada,
  com probabilidade igual por item, entre LPs, CDs e fitas K7. Retorna
  `204 No Content` quando a coleção está vazia.
- Para evitar a repetição imediata, envie `previousGuid` e `previousFormat`
  (`vinyl`, `cd` ou `k7`) juntos. Se só houver um item ele poderá se repetir.
- O DTO inclui `guid`, `format`, `artist`, `album`, `year`, `photo` e
  `listenCount`. Use a rota de audição do formato retornado; o ranking existente
  já utiliza o mesmo contador. Nenhuma atualização adicional do banco é necessária
  se os scripts 001 e 002 já foram aplicados.
