# Instrucoes para agentes

- Leia os projetos e a tela relacionada antes de editar; mantenha as alteracoes focadas no pedido.
- `TowerDefense.Core` contém regras sem dependência do MonoGame. Mantenha lógica independente de plataforma nesse projeto.
- `TowerDefense.Shared` é compilado pelos projetos Desktop e Android por inclusão de arquivos via link. Mudanças nele devem permanecer compatíveis com ambos.
- Use as versões de framework definidas nos projetos: Desktop `net8.0`, Android `net10.0-android`.
- Não adicione assets ou etapas de Content Pipeline sem necessidade; a arte e a fonte atuais são geradas no código.
- Valide alterações compartilhadas com `make desktop` e `make android` quando o workload Android estiver instalado.
- Execute `dotnet test tests/TowerDefense.Tests/TowerDefense.Tests.csproj --configuration Release` para validar as regras do Core.
- Use `make help` para consultar alvos de build e execução. Veja o `README.md` para requisitos e setup do Android.
- Nunca altere nada no git