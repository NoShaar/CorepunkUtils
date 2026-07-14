# Corepunk Navigator

Minimapa externo e não oficial da Ilha da Prisão para Corepunk. O aplicativo exibe um overlay independente sobre o jogo, com marcadores do mapa e uma posição manual definida pelo próprio usuário.

> [Baixar a versão mais recente](https://github.com/NoShaar/CorepunkUtils/releases/latest)
>
> Se você quer apenas usar o aplicativo, abra o link acima e baixe o arquivo `CorepunkNavigator-vX.Y.Z-win-x64.zip` da versão mais recente na seção **Assets**. Não é necessário baixar o código-fonte nem executar comandos.

## Recursos

- Mapa interativo da Ilha da Prisão.
- Filtros para bosses, lojas, pontos de extração e baús.
- Marcação manual da posição com dois cliques no mapa.
- Tamanho, posição e opacidade configuráveis.
- Modo bloqueado, no qual os cliques atravessam o overlay e chegam ao jogo.
- Opção para exibir o minimapa somente enquanto o Corepunk estiver em foco.
- Atalhos globais e controle pela área de notificação do Windows.

## Instalação para usuários

### Requisitos

- Windows 10 versão 1809 ou posterior, ou Windows 11, ambos em 64 bits.
- [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) instalado. Ele normalmente já acompanha versões atuais do Windows.
- Conexão com a internet para carregar o mapa e seus marcadores.

### Como instalar

1. Abra a página da [versão mais recente](https://github.com/NoShaar/CorepunkUtils/releases/latest).
2. Em **Assets**, baixe `CorepunkNavigator-vX.Y.Z-win-x64.zip`, sempre escolhendo a versão mais recente.
3. Extraia todo o conteúdo do ZIP para uma pasta de sua escolha.
4. Mantenha `CorepunkNavigator.exe` e a pasta `Assets` juntos.
5. Execute `CorepunkNavigator.exe`.

O aplicativo é portátil: não possui instalador e não exige privilégios de administrador. Para removê-lo, encerre o aplicativo e apague a pasta extraída. As preferências ficam em `%LOCALAPPDATA%\CorepunkNavigator` e podem ser apagadas separadamente caso você também queira redefinir as configurações.

O executável ainda não possui assinatura digital. Por isso, o Windows SmartScreen pode apresentar um aviso. Baixe o programa somente pela página oficial de Releases deste repositório e confira o hash SHA-256 disponibilizado junto da versão.

## Como usar

1. Abra o Corepunk Navigator. Na primeira execução, o painel de configuração será apresentado uma vez. Nas próximas, o aplicativo iniciará na área de notificação, junto aos ícones ocultos do Windows.
2. Clique com o botão direito no ícone para abrir o menu, mostrar ou ocultar o minimapa ou encerrar o aplicativo.
3. Use a engrenagem ao lado do minimapa para abrir as configurações.
4. Use o lápis para entrar no modo de edição. Nesse modo, você pode mover e redimensionar o overlay.
5. Dê dois cliques no mapa para marcar manualmente sua posição.
6. Bloqueie novamente o overlay antes de jogar para que ele não receba seus cliques.

### Atalhos

| Ação | Atalho |
| --- | --- |
| Mostrar ou ocultar o minimapa | `Ctrl + Shift + Caps Lock` |
| Bloquear ou editar o minimapa | `Ctrl + Shift + Tab` |

Para o overlay aparecer sobre o jogo, utilize o Corepunk em modo janela ou janela sem bordas. Tela cheia exclusiva pode impedir a exibição de janelas externas.

## Segurança e privacidade

O Corepunk Navigator foi projetado como uma janela externa e independente. Ele:

- não lê nem escreve a memória do Corepunk;
- não injeta DLLs ou código no processo do jogo;
- não intercepta o tráfego de rede do jogo;
- não captura a tela;
- não executa macros, cliques ou comandos no jogo;
- não acessa arquivos da instalação ou da conta do Corepunk;
- detecta o jogo somente pelo título e pelo estado de foco de uma janela visível do Windows;
- não possui telemetria própria nem coleta dados pessoais.

As configurações do overlay e a posição manual são armazenadas somente no perfil local do Windows. Para exibir o mapa, o WebView2 acessa `unpkg.com` para carregar o Leaflet e a CDN usada pelos dados autorizados do mapa. Esses serviços externos podem receber dados técnicos normais de uma conexão web, como endereço IP e agente do navegador.

Esse modelo reduz comportamentos invasivos, mas não representa garantia de aprovação permanente por parte do jogo. As regras do Corepunk podem mudar; cada usuário deve consultar os termos e comunicados oficiais antes de usar qualquer ferramenta externa.

## Desenvolvimento

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- Windows 10/11 em 64 bits
- Microsoft Edge WebView2 Runtime
- Git, caso queira clonar o repositório

### Clonar e executar

```powershell
git clone https://github.com/NoShaar/CorepunkUtils.git
cd CorepunkUtils
dotnet restore
dotnet run
```

### Compilar

```powershell
dotnet build -c Release
```

### Gerar uma publicação para Windows x64

```powershell
dotnet publish .\CorepunkNavigator.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o .\publish\win-x64
```

Os arquivos necessários serão gerados em `publish\win-x64`. Ao distribuir o aplicativo, inclua o executável e a pasta `Assets`; arquivos `.pdb` e `.xml` de documentação não são necessários para usuários finais.

## Créditos e aviso legal

Os dados do mapa são utilizados com autorização de [corepunk.help](https://corepunk.help/tools/prison-island-map). Corepunk e suas marcas pertencem aos respectivos detentores.

Este é um projeto feito por fãs, sem afiliação, patrocínio ou endosso da Artificial Core. O repositório não contém arquivos pessoais, credenciais, saves nem arquivos extraídos da instalação local do jogo.
