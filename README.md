# Reino das Barreiras

Jogo de tower defense feito com MonoGame. Os inimigos atravessam o mapa por caminhos que mudam conforme o jogador coleta recursos e constrói torres-barreira. Entre as batalhas, o jogador evolui uma cidade que gera recursos e libera melhorias para as próximas fases.

## Funcionalidades

- Cinco biomas com dez ondas cada; vencer uma fase libera a seguinte.
- Coleta de madeira, pedra e metal no mapa da batalha, manualmente ou com aldeões contratados.
- Essência obtida ao derrotar inimigos, usada para contratar aldeões e armazenada entre batalhas.
- Torres que atacam ou desviam inimigos sem permitir bloquear completamente o caminho.
- Cidade com construções que liberam torres e melhoram dano, alcance, cadência e recursos iniciais.
- Menu inicial para continuar o progresso salvo ou começar um novo jogo.
- Tela "Sobre" com link para o repositório, links às licenças open source das dependências, versão da tag de release e data/hora UTC do build.
- Opções de som, vibração e idioma (pt-br, en, es), armazenadas nas configurações locais.
- Efeitos sonoros próprios para ataques das torres, impactos e chegada de inimigos à base, com vibração correspondente no Android ou em controles compatíveis no Desktop. Som e vibração podem ser ativados separadamente.
- No Android, o jogo usa tela cheia imersiva; deslize a partir da borda para mostrar temporariamente as barras do sistema.
- Salvamento automático do progresso em `save.json`; preferências em `settings.json`, ambos em `LocalApplicationData`.

## Tecnologias

- **C# e .NET**: projeto Core e Desktop usam `net8.0`; o projeto Android usa `net10.0-android`.
- **MonoGame 3.8.4**: `DesktopGL` para desktop e `MonoGame.Framework.Android` para Android.
- **Android SDK e Java SDK (JDK)**: dependências necessárias para compilar a versão Android; o workload .NET para Android pode instalá-las.
- **Make**: atalhos para compilar, executar e limpar os projetos.

Não é necessário baixar assets ou configurar um pipeline de conteúdo: a fonte bitmap, os elementos gráficos e os efeitos sonoros são gerados pelo próprio código.

## Estrutura do projeto

| Caminho | Responsabilidade |
|---|---|
| `src/TowerDefense.Core` | Regras do jogo sem dependência do MonoGame: cidade, recursos, mapas, pathfinding e batalhas. |
| `src/TowerDefense.Shared` | Telas, entrada, interface e renderização MonoGame compartilhadas pelas plataformas. |
| `src/TowerDefense.Desktop` | Inicialização para Windows e Linux com MonoGame DesktopGL. |
| `src/TowerDefense.Android` | Inicialização e configuração do pacote Android. |
| `Makefile` | Comandos comuns de build, setup Android, execução e limpeza. |

Os projetos Desktop e Android incluem os arquivos de `TowerDefense.Shared` por link e referenciam `TowerDefense.Core`. Ao adicionar um arquivo compartilhado, confirme que ele compila nos dois destinos.

## Requisitos

- .NET SDK 8.0 ou posterior para compilar o projeto Desktop (`net8.0`).
- .NET SDK 10.0 ou posterior para compilar o projeto Android (`net10.0-android`).
- `make` para usar os comandos deste guia.
- Para Android: workload .NET Android, Android SDK e Java SDK (JDK). Um emulador ou dispositivo conectado só é necessário para executar o APK, não para compilá-lo.

Confira os SDKs .NET instalados com:

```sh
dotnet --list-sdks
```

## Desktop

Na raiz do repositório, compile e execute:

```sh
make desktop
make run-desktop
```

`make run-desktop` compila e inicia o jogo. Para escolher a configuração:

```sh
make desktop CONFIGURATION=Debug
make desktop CONFIGURATION=Release
```

Sem Make, os comandos equivalentes são:

```sh
dotnet build src/TowerDefense.Desktop/TowerDefense.Desktop.csproj --configuration Release
dotnet run --project src/TowerDefense.Desktop/TowerDefense.Desktop.csproj
```

## Android

### Setup do SDK Android

1. Instale o **.NET SDK 10.0 ou posterior** e o `make`.
2. Na raiz do repositório, instale o workload .NET para Android e as dependências solicitadas pelo projeto:

   ```sh
   make setup-android
   ```

   O alvo executa `dotnet workload install android` e o alvo MSBuild `InstallAndroidDependencies`, que instala/atualiza as ferramentas Android e o JDK necessários e aceita as licenças do SDK para essa instalação. Por padrão, usa `$HOME/Android/Sdk` e `$HOME/.dotnet/java`; é possível alterar os destinos ao chamar o Make:

   ```sh
   make setup-android ANDROID_SDK_DIR="/caminho/absoluto/android-sdk" JAVA_SDK_DIR="/caminho/absoluto/jdk"
   ```

3. Se já tiver SDK/JDK instalados em locais personalizados, configure as variáveis de ambiente antes de compilar:

   ```sh
   export ANDROID_HOME="/caminho/absoluto/para/android-sdk"
   export JAVA_HOME="/caminho/absoluto/para/jdk"
   export PATH="$ANDROID_HOME/platform-tools:$PATH"
   ```

   Em Windows, configure `ANDROID_HOME` e `JAVA_HOME` nas variáveis de ambiente do sistema ou do usuário. Use caminhos absolutos. Os alvos `make android` também aceitam `ANDROID_SDK_DIR` e `JAVA_SDK_DIR` para apontar para essas instalações. Para detalhes e alternativas de instalação, consulte a documentação oficial de [dependências do .NET para Android](https://learn.microsoft.com/dotnet/android/getting-started/installation/dependencies).

   Após o setup padrão, configure `ANDROID_HOME` para localizar `adb`:

   ```sh
   export ANDROID_HOME="${ANDROID_HOME:-$HOME/Android/Sdk}"
   export PATH="$ANDROID_HOME/platform-tools:$PATH"
   ```

### Compilar e executar

Compile o APK em Release:

```sh
make android
```

Para Debug ou build de ambas as plataformas:

```sh
make android CONFIGURATION=Debug
make all
```

O APK é gerado em `src/TowerDefense.Android/bin/Release/net10.0-android/`. Para instalar em um dispositivo/emulador conectado, use `adb` (ou o caminho completo para o executável em `platform-tools`):

```sh
"$ANDROID_HOME/platform-tools/adb" install -r src/TowerDefense.Android/bin/Release/net10.0-android/com.brunoshiroma.towerdefense-Signed.apk
```

O emulador e a imagem do sistema são opcionais e devem ser instalados separadamente, por exemplo pelo Android Studio.

## Comandos Make

| Comando | Ação |
|---|---|
| `make` ou `make all` | Compila Desktop e Android em Release. |
| `make desktop` | Compila Desktop. |
| `make android` | Compila Android. |
| `make setup-android` | Instala o workload e as dependências Android. |
| `make run-desktop` | Compila e executa Desktop. |
| `make clean` | Limpa os dois projetos. |
| `make help` | Exibe os alvos disponíveis. |

## Controles

- Mouse ou toque para interagir.
- Espaço inicia a próxima onda.
- Botão `PAUSA` ou tecla `P` pausa e retoma a batalha.
- Teclas `1` a `4` selecionam uma torre.
- Primeiro toque em um local mostra a rota com a torre; toque novamente no mesmo local para construir.
- Contrate aldeões com essência e use o botão de fila para clicar e arrastar sobre os nós de recursos.
- Botão direito cancela a seleção de construção ou o modo de enfileirar coleta.

## Testes e releases

Os testes das regras do Core estão em `tests/TowerDefense.Tests` e podem ser executados localmente com:

```sh
dotnet test tests/TowerDefense.Tests/TowerDefense.Tests.csproj --configuration Release
```

Pull requests executam os testes e builds Desktop/Android no GitHub Actions. Ao enviar uma tag começando com `v` (por exemplo, `v1.0.0`), o workflow cria uma release (ou usa a já existente para a tag) com pacotes para Linux x64/ARM64, Windows x64/ARM64 e Android. Os pacotes nativos SDL/OpenAL usados pelo Desktop incluem as arquiteturas x64 e ARM64.

Na release Android, a tag deve seguir `vMAJOR.MINOR.PATCH` (sem sufixos); o nome da versão é derivado dela, sem o `v`, e o `versionCode` é calculado como `MAJOR * 1.000.000 + MINOR * 1.000 + PATCH`, para que versões mais novas tenham códigos Android maiores. O mapeamento aceita `MINOR` e `PATCH` até 999, respeitando o limite de `versionCode` do Android.
