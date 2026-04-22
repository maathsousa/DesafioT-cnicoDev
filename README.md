# Cotações RPA — Desafio Técnico

Sistema automatizado de coleta e disponibilização de cotações de moedas em tempo real.

## Visão Geral da Solução

O projeto é composto por dois serviços independentes que se comunicam via banco de dados compartilhado:

- **RpaWorker**: Worker Service em background que consulta a [AwesomeAPI](https://economia.awesomeapi.com.br/) a cada 5 minutos e persiste as cotações de USD, EUR e BTC em um banco SQLite.
- **WebApi**: API RESTful em ASP.NET Core que expõe os dados coletados para consumo externo.

```
┌─────────────────────────┐         ┌──────────────────────────┐
│       RpaWorker         │         │         WebApi           │
│  (Background Service)   │         │    (ASP.NET Core API)    │
│                         │         │                          │
│  A cada 5 min:          │         │  GET /cotacoes           │
│  → Chama AwesomeAPI     │  SQLite │  GET /cotacoes/ultima    │
│  → Salva cotações       │◄───────►│  GET /cotacoes/{moeda}   │
└─────────────────────────┘  Volume └──────────────────────────┘
           │                Docker               │
           └──────────────────────────────────────┘
                      Porta 8080 exposta
```

## Como Rodar o Projeto

### Pré-requisitos

- [Docker](https://docs.docker.com/get-docker/)
- [Docker Compose](https://docs.docker.com/compose/)

### Passo a passo

```bash
# 1. Clone o repositório
git clone https://github.com/maathsousa/DesafioT-cnicoDev.git
cd DesafioT-cnicoDev

# 2. Suba os containers
docker compose up --build

# 3. Acesse a aplicação
# Dashboard:   http://localhost:8080
# Swagger UI:  http://localhost:8080/swagger
# Última cotação: http://localhost:8080/cotacoes/ultima
```

A API estará disponível em `http://localhost:8080`.

## Endpoints da API

| Método | Rota                | Descrição                                                 |
| ------ | ------------------- | --------------------------------------------------------- |
| GET    | `/`                 | Dashboard visual com cards e histórico de coletas         |
| GET    | `/cotacoes`         | Lista todas as cotações com paginação (`?page=1&size=20`) |
| GET    | `/cotacoes/ultima`  | Última cotação de cada moeda coletada                     |
| GET    | `/cotacoes/{moeda}` | Histórico das últimas 50 cotações de uma moeda            |

**Exemplo de resposta** (`GET /cotacoes/ultima`):

```json
[
  {
    "id": 1,
    "moeda": "Dólar Americano/Real Brasileiro",
    "valor": 5.14,
    "variacao": -0.23,
    "coletadoEm": "2024-01-15T14:30:00Z"
  }
]
```

## Decisões Arquiteturais

**Por que AwesomeAPI?**
A fonte de dados escolhida é uma API JSON pública e gratuita, o que torna a coleta mais resiliente do que scraping de HTML — não há risco de quebrar por mudanças no layout de uma página. É o equivalente "responsável" ao que o desafio chama de RPA.

**Por que SQLite com volume Docker?**
SQLite elimina a necessidade de um container de banco separado, reduzindo a complexidade da infraestrutura. O dado fica num volume Docker compartilhado entre os dois serviços, que montam o mesmo arquivo de banco.

**Por que Minimal API ao invés de Controllers?**
Para uma API com poucos endpoints como essa, a Minimal API do .NET 8 é mais direta e evita boilerplate desnecessário, sem perder a clareza.

**Resiliência do Worker:**
O `CotacaoService` captura `HttpRequestException` separadamente de erros gerais, logando o problema sem derrubar o serviço. O worker simplesmente aguarda o próximo ciclo de 5 minutos e tenta novamente — comportamento adequado para falhas de rede transitórias.

**Separação de responsabilidades:**

- `CotacaoService`: responsável apenas por buscar e mapear os dados externos.
- `RpaWorkerService`: responsável pelo ciclo de execução e persistência.
- `AppDbContext`: camada de acesso ao banco de dados.

## O que Melhoraria com Mais Tempo

- **Testes automatizados**: Unit tests para `CotacaoService` com mock do `HttpClient`, e integration tests para os endpoints da API.
- **Retry Policy com Polly**: Implementar backoff exponencial nas chamadas HTTP para maior resiliência.
- **Health Checks**: Adicionar endpoints `/health` em ambos os serviços para monitoramento.
- **Configuração via variáveis de ambiente**: Mover o intervalo de coleta e a URL da API para `appsettings.json` ou `.env`.
- **Swagger com exemplos**: Enriquecer a documentação com descrições e exemplos de resposta nos endpoints.
- **Limpeza de dados antigos**: Um job periódico para remover cotações com mais de X dias e evitar crescimento infinito do banco.
