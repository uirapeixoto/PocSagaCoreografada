# 📚 Índice de Documentação — POC Saga Coreografada

> Mapa de navegação da documentação. Comece aqui para encontrar o que procura.

---

## 🗺️ Fluxo de Leitura Recomendado

### **Se você é novo no projeto (Developer onboarding)**
```
1. README.md (raiz)
   ↓
2. arquitetura.md (visão geral)
   ↓
3. poc-saga-coreografada-kafka-dotnet.md (especificação técnica)
   ↓
4. SDD.md (design de domínio)
   ↓
5. API-CONTRACTS.md (contratos de evento)
   ↓
6. TASKS.md (tarefas atuais)
```

### **Se você vai operar / suportar**
```
1. README.md (raiz)
   ↓
2. RUNBOOK-operacoes.md (startup, health checks, escala)
   ↓
3. GUIA-troubleshooting.md (diagnóstico de problemas)
   ↓
4. RUNBOOK-caminho-feliz.md (testar fluxos)
```

### **Se você vai revisar arquitetura**
```
1. arquitetura.md (diagramas C4, decisões)
   ↓
2. SDD.md (ADRs, design)
   ↓
3. poc-saga-coreografada-kafka-dotnet.md (especificação)
```

### **Se você precisa fazer QA / testes**
```
1. RUNBOOK-caminho-feliz.md (happy path manual)
   ↓
2. API-CONTRACTS.md (payloads corretos)
   ↓
3. GUIA-troubleshooting.md (se algo falhar)
```

---

## 📖 Mapa de Documentos

```mermaid
graph TB
    subgraph "🌍 Entrada"
        README["<b>README.md</b><br/>(Raiz do projeto)<br/>Quick start<br/>Comandos úteis"]
    end
    
    subgraph "🏗️ Arquitetura & Design"
        ARCH["<b>arquitetura.md</b><br/>Diagramas C4<br/>Padrões<br/>Decisões"]
        SDD["<b>SDD.md</b><br/>Design de Domínio<br/>ADRs<br/>Pipeline"]
        POC["<b>poc-saga-coreografada-kafka-dotnet.md</b><br/>Especificação técnica<br/>Tópicos Kafka<br/>Contrato de evento"]
    end
    
    subgraph "📋 Contratos & Backlog"
        CONTRACTS["<b>API-CONTRACTS.md</b><br/>Payloads de evento<br/>Endpoints REST<br/>Versionamento"]
        TASKS["<b>TASKS.md</b><br/>Backlog<br/>Fases de implementação<br/>Status atual"]
    end
    
    subgraph "⚙️ Operações"
        RUNBOOK["<b>RUNBOOK-operacoes.md</b><br/>Startup & Shutdown<br/>Health checks<br/>Procedimentos operacionais<br/>Escala Kubernetes<br/>Backup & DR"]
        TROUBLE["<b>GUIA-troubleshooting.md</b><br/>Diagnóstico de problemas<br/>Soluções<br/>Matriz rápida<br/>Escalação"]
    end
    
    subgraph "🧪 Testes"
        HAPPY["<b>RUNBOOK-caminho-feliz.md</b><br/>Happy path manual<br/>Passos por passo<br/>Verificações"]
    end
    
    README -->|"Arquitetos"| ARCH
    README -->|"Devs novos"| SDD
    README -->|"DevOps"| RUNBOOK
    README -->|"QA"| HAPPY
    
    ARCH -->|"Detalha"| POC
    ARCH -->|"Design"| SDD
    
    SDD -->|"Implementa"| CONTRACTS
    SDD -->|"Backlog"| TASKS
    
    CONTRACTS -->|"Valida"| HAPPY
    
    RUNBOOK -->|"Se falhar"| TROUBLE
    
    HAPPY -->|"Problemas"| TROUBLE
    
    style README fill:#cfe2ff
    style ARCH fill:#d1ecf1
    style RUNBOOK fill:#fff3cd
    style TROUBLE fill:#f8d7da
    style HAPPY fill:#d4edda
```

---

## 🎯 Matriz de Documentos por Público

### **Desenvolvedores (Novos)**
| Ler | Segundo | Referência |
|-----|---------|------------|
| [README.md](../README.md) | [arquitetura.md](arquitetura.md) | [API-CONTRACTS.md](API-CONTRACTS.md) |
| [SDD.md](SDD.md) | [poc-saga-coreografada-kafka-dotnet.md](poc-saga-coreografada-kafka-dotnet.md) | [TASKS.md](TASKS.md) |

**Por que:** Entender a arquitetura, design de domínio, e contratos antes de escrever código.

---

### **Arquitetos / Tech Leads**
| Ler | Análise | Referência |
|-----|--------|------------|
| [arquitetura.md](arquitetura.md) | [SDD.md](SDD.md) | [poc-saga-coreografada-kafka-dotnet.md](poc-saga-coreografada-kafka-dotnet.md) |
| [TASKS.md](TASKS.md) | [RUNBOOK-operacoes.md](RUNBOOK-operacoes.md) | — |

**Por que:** Validar decisões, planejar fases, revisar trade-offs.

---

### **DevOps / SRE**
| Ler | Operação | Emergência |
|-----|----------|-----------|
| [README.md](../README.md) | [RUNBOOK-operacoes.md](RUNBOOK-operacoes.md) | [GUIA-troubleshooting.md](GUIA-troubleshooting.md) |
| — | — | — |

**Por que:** Startup/shutdown, health checks, escala, backup, troubleshooting.

---

### **QA / Testers**
| Ler | Teste Manual | Problemas |
|-----|--------------|-----------|
| [README.md](../README.md) | [RUNBOOK-caminho-feliz.md](RUNBOOK-caminho-feliz.md) | [GUIA-troubleshooting.md](GUIA-troubleshooting.md) |
| [API-CONTRACTS.md](API-CONTRACTS.md) | — | — |

**Por que:** Validar happy path, verificar payloads, diagnosticar falhas.

---

### **Gerentes / Product**
| Para Entender | Para Status | Roadmap |
|---------------|-------------|---------|
| [README.md](../README.md) | [TASKS.md](TASKS.md) | [RUNBOOK-operacoes.md](RUNBOOK-operacoes.md) |

**Por que:** Visão high-level, progresso das fases, planejamento de escalabilidade.

---

## 📄 Descrição Breve de Cada Documento

### **README.md** (Raiz)
```
📍 Localização: /README.md
👥 Público: Todos
⏱️ Tempo de leitura: 10 min
🎯 Propósito: Porta de entrada; quick start; comandos úteis

✅ Contém:
- O que é a POC
- Quick start (3 passos para rodar)
- Estrutura do projeto
- Fluxos (happy path + compensação)
- Padrões arquiteturais
- Stack técnico
- Troubleshooting rápido
```

---

### **arquitetura.md**
```
📍 Localização: /docs/arquitetura.md
👥 Público: Arquitetos, Sêniors, Tech Leads
⏱️ Tempo de leitura: 30 min
🎯 Propósito: Visão completa da arquitetura

✅ Contém:
- Diagramas C4 (Context, Container, Component)
- Responsabilidades por serviço
- Tópicos Kafka e fluxo de eventos
- Padrões arquiteturais implementados
- Stack técnico
- Decisões arquiteturais com rationale
- 8 Pontos de melhoria estrutural
- Resumo executivo
```

---

### **poc-saga-coreografada-kafka-dotnet.md**
```
📍 Localização: /docs/poc-saga-coreografada-kafka-dotnet.md
👥 Público: Todos (referência técnica)
⏱️ Tempo de leitura: 20 min
🎯 Propósito: Especificação técnica do sistema

✅ Contém:
- Cenário da POC
- Fluxo feliz (sequence diagram)
- Fluxo de compensação (sequence diagram)
- Contrato de evento (EventEnvelope)
- Tópicos Kafka (tabela completa)
- Bibliotecas .NET recomendadas
- Configuração do broker
- Padrões de resiliência
```

---

### **SDD.md**
```
📍 Localização: /docs/SDD.md
👥 Público: Devs, Arquitetos
⏱️ Tempo de leitura: 40 min
🎯 Propósito: Software Design Document (Design de Domínio)

✅ Contém:
- Contexto e requisitos
- Design de domínio (agregados, value objects)
- Pipeline de processamento por serviço
- Decisões arquiteturais (ADRs)
- Resiliência (retry, circuit breaker, timeout)
- Observabilidade (logging, tracing, métricas)
- Testes (estratégia por nível)
- Escalabilidade
```

---

### **API-CONTRACTS.md**
```
📍 Localização: /docs/API-CONTRACTS.md
👥 Público: Devs, QA
⏱️ Tempo de leitura: 20 min
🎯 Propósito: Contratos de evento e REST

✅ Contém:
- EventEnvelope (estrutura JSON)
- 9 Payloads de evento (1 por evento)
- Endpoints REST por serviço:
  - POST /orders (Order Service)
  - GET endpoints (leitura)
- Códigos HTTP esperados
- Exemplos de requisição/resposta
- Versionamento de contrato
```

---

### **TASKS.md**
```
📍 Localização: /docs/TASKS.md
👥 Público: Gerentes, Devs
⏱️ Tempo de leitura: 15 min
🎯 Propósito: Backlog e status de implementação

✅ Contém:
- Fases de desenvolvimento (Fase 1 a 5)
- Tasks por fase (com status: DONE / TODO / IN PROGRESS)
- "Como rodar localmente"
- Notas de design (divergências doc vs código)
- Notas de implementação (decisões tomadas)
```

---

### **RUNBOOK-operacoes.md**
```
📍 Localização: /docs/RUNBOOK-operacoes.md
👥 Público: DevOps, SRE, Operações
⏱️ Tempo de leitura: 30 min
🎯 Propósito: Manual de operações

✅ Contém:
- Startup & Shutdown (docker compose)
- Health checks (endpoints, Kafka, PostgreSQL)
- 6 Procedimentos operacionais comuns
- Escala horizontal (Docker Compose + Kubernetes)
- Backup & Disaster Recovery
- Monitoramento (Prometheus + Grafana)
- 5 Incidentes críticos com soluções
- Checklist pré-deploy
- Escalação para Platform Team
```

---

### **GUIA-troubleshooting.md**
```
📍 Localização: /docs/GUIA-troubleshooting.md
👥 Público: Devs, DevOps, QA, SRE
⏱️ Tempo de leitura: 45 min (referência; ler seções conforme necessário)
🎯 Propósito: Diagnóstico e soluções para problemas

✅ Contém:
- 4 Problemas de Startup
- 4 Problemas de Conectividade
- 5 Problemas de Dados (Postgres)
- 3 Problemas de Sagas (fluxo)
- 2 Problemas de Performance
- 3 Problemas de Logs & Observabilidade
- 2 Problemas de Testes
- Matriz de Diagnóstico Rápido (10 sintomas → solução)
```

---

### **RUNBOOK-caminho-feliz.md**
```
📍 Localização: /docs/RUNBOOK-caminho-feliz.md
👥 Público: QA, Devs, Testers
⏱️ Tempo de leitura: 15 min
🎯 Propósito: Como testar o happy path manualmente

✅ Contém:
- Setup (docker compose, portas)
- Passo-a-passo: criar pedido → verificar saga
- Verificações de sucesso em cada etapa
- Queries SQL para validar dados
- Logs para buscar
- Variações de teste (valores, SKUs)
```

---

## 🔗 Links Rápidos

### **Iniciante?**
→ Comece com [README.md](../README.md) e depois [arquitetura.md](arquitetura.md)

### **Precisa de Help?**
→ [GUIA-troubleshooting.md](GUIA-troubleshooting.md)

### **Como operar?**
→ [RUNBOOK-operacoes.md](RUNBOOK-operacoes.md)

### **Quer testar?**
→ [RUNBOOK-caminho-feliz.md](RUNBOOK-caminho-feliz.md)

### **Precisa de especificação?**
→ [API-CONTRACTS.md](API-CONTRACTS.md)

### **Quer entender design?**
→ [SDD.md](SDD.md)

### **Qual é o status?**
→ [TASKS.md](TASKS.md)

---

## 📊 Estatísticas da Documentação

| Documento | Páginas | Diagramas | Comandos | Exemplos |
|-----------|---------|----------|----------|----------|
| README.md | ~6 | 3 | 15+ | 10+ |
| arquitetura.md | ~15 | 6 | 5 | 5 |
| poc-saga-coreografada-kafka-dotnet.md | ~8 | 2 | 3 | 10 |
| SDD.md | ~12 | 2 | 0 | 5 |
| API-CONTRACTS.md | ~5 | 0 | 0 | 20+ |
| TASKS.md | ~8 | 0 | 0 | 0 |
| RUNBOOK-operacoes.md | ~18 | 1 | 50+ | 15 |
| GUIA-troubleshooting.md | ~22 | 1 | 80+ | 20 |
| RUNBOOK-caminho-feliz.md | ~8 | 1 | 10+ | 5 |
| **Total** | **~102** | **16** | **~160** | **~90** |

---

## 🎓 Como Usar Este Índice

### **Opção 1: Fluxo Linear**
Se é novo, siga a seção "Fluxo de Leitura Recomendado" no topo.

### **Opção 2: Por Público**
Encontre sua função na "Matriz de Documentos por Público" e leia nessa ordem.

### **Opção 3: Por Problema**
Se tem um problema agora, vá direto ao [GUIA-troubleshooting.md](GUIA-troubleshooting.md).

### **Opção 4: Navegação Mapa**
Use o diagrama Mermaid para entender as dependências entre docs.

---

## ✅ Checklist de Leitura Recomendada

### **Primeiras 2 horas (Developer Onboarding)**
- [ ] [README.md](../README.md) (10 min)
- [ ] [arquitetura.md](arquitetura.md) (30 min)
- [ ] [RUNBOOK-caminho-feliz.md](RUNBOOK-caminho-feliz.md) (15 min) — rodar o projeto
- [ ] [API-CONTRACTS.md](API-CONTRACTS.md) (10 min)
- [ ] [SDD.md](SDD.md) — escanear (20 min)

### **Primeiros 3 dias**
- [ ] [poc-saga-coreografada-kafka-dotnet.md](poc-saga-coreografada-kafka-dotnet.md) (20 min)
- [ ] [TASKS.md](TASKS.md) (10 min)
- [ ] Explorar código: `src/Order.Service/` (2 horas)
- [ ] Criar seu primeiro endpoint (1 hora)

### **Primeira semana**
- [ ] [SDD.md](SDD.md) completo (40 min)
- [ ] [GUIA-troubleshooting.md](GUIA-troubleshooting.md) — seções relevantes (30 min)
- [ ] Explorar todos os serviços (2 horas)
- [ ] Rodar testes `dotnet test` (30 min)

---

## 🚀 Próximas Ações

1. **Bookmark este arquivo** → `Ctrl+D` / `Cmd+D`
2. **Compartilhar com novo dev** → Link para esta página
3. **Adicionar ao onboarding** → Incluir no checklist de novos hires
4. **Manter atualizado** → Revisar quarterly

---

## 📝 Versão & Histórico

| Versão | Data | Mudanças |
|--------|------|----------|
| 1.0 | 2026-08-24 | Índice inicial com 9 documentos |

---

**Última atualização:** 2026-08-24  
**Próxima revisão:** 2026-09-24  
**Mantido por:** Platform Team
