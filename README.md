# Reino das Barreiras - Tower Defense (MonoGame)

Tower defense onde os inimigos andam livremente pelo mapa e as **torres sao barreiras** que desviam o caminho
(o caminho nunca pode ser totalmente bloqueado). Entre as batalhas voce gerencia uma **cidade**.

## Jogabilidade
- **Fases**: Floresta, Caverna, Tundra, Deserto e Caatinga (cada uma desbloqueia a proxima ao vencer 10 ondas).
- **Recursos na fase**: toque em arvores (madeira), rochas (pedra) e minerios (metal) para coletar; eles sao o material das torres.
  Cada recurso removido tambem abre novos caminhos para os inimigos.
- **Torres**: Muro (barreira barata), Arqueira, Canhao (precisa de Ferreiro) e Gelo (precisa de Alquimista). Podem ser evoluidas ou vendidas.
- **Cidade**: cidadaos geram ouro, que financia o ouro inicial das batalhas. Recursos coletados evoluem a Prefeitura, Casas, Mercado,
  Ferreiro (dano), Oficina (alcance/cadencia), Alquimista (gelo) e Armazem (recursos iniciais).
- **Controles**: mouse/toque. Espaco = proxima onda, 1-4 = escolher torre, botao direito = cancelar, Esc = sair.
- O progresso e salvo automaticamente (`save.json` em LocalApplicationData).

## Estrutura
| Projeto | Descricao |
|---|---|
| `src/TowerDefense.Core` | Regras do jogo sem dependencia de framework (mapa, pathfinding, batalha, cidade). |
| `src/TowerDefense.Shared` | Codigo MonoGame compartilhado (renderizacao, UI, telas), incluido por link em cada plataforma. Sem assets: fonte e graficos sao gerados em codigo. |
| `src/TowerDefense.Desktop` | Windows / Linux (MonoGame DesktopGL). |
| `src/TowerDefense.Android` | Android (MonoGame.Framework.Android, requer `dotnet workload install android`). |

## Executando
```
dotnet run --project src/TowerDefense.Desktop
dotnet build src/TowerDefense.Android -c Release   # requer workload android
dotnet publish src/TowerDefense.Desktop -c Release -r win-x64    # ou linux-x64
```
