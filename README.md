# AcuideMonitor

![CI](https://github.com/SEU_USUARIO/SEU_REPO/actions/workflows/ci.yml/badge.svg)

Backend em .NET para mapear a batimetria, o volume e indicadores de qualidade da água
de um açude, a partir de levantamentos feitos por um barco autônomo (por enquanto, simulado).

## Problema
Conhecer o relevo do fundo e acompanhar assoreamento e qualidade da água é caro com
barco tripulado e equipamento profissional. Um barco pequeno e barato, repetindo o
levantamento ao longo do tempo, tornaria isso acessível.

## Status
Em desenvolvimento. Domínio concluído e testado (62 testes). Hardware pausado: o
software vem primeiro, com dados simulados.

## Arquitetura
Clean Architecture: Domain, Application (CQRS + MediatR), Infrastructure (EF Core + MySQL),
Api (REST + JWT), Mcp (ferramentas para agente de IA), Simulator.

## Como rodar os testes
    dotnet test

## Roadmap
- [x] Domain + testes
- [ ] Application (MediatR)
- [ ] Infrastructure (EF Core + MySQL + Docker)
- [ ] API
- [ ] Simulador
- [ ] Volume e mapa
- [ ] Dashboard React
- [ ] Servidor MCP e agente
- [ ] Dados reais (Arduino → API)

## Aviso
Dados de qualidade da água de sensores caseiros indicam tendências e não comprovam
poluição. O projeto fala em "indicadores" e os compara com dados oficiais.