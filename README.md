<div align="center">

<img src="docs/logos/Orbita.png" width="96" height="96" alt="Logo Órbita">

# J.A.R.V.I.S

**Seu PC, ao som da sua voz.**

Assistente em português para Windows com controle remoto pelo Android.

[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-1674CE?style=flat-square)](https://r4faelmendes.github.io/J.A.R.V.I.S/#downloads)
[![Android](https://img.shields.io/badge/Android-5.0%2B-178257?style=flat-square)](https://r4faelmendes.github.io/J.A.R.V.I.S/#downloads)
[![.NET](https://img.shields.io/badge/.NET-8-6543BA?style=flat-square)](#compilar-e-testar)

**[Baixar aplicativos](https://r4faelmendes.github.io/J.A.R.V.I.S/#downloads)**　·　[Explorar os temas](https://r4faelmendes.github.io/J.A.R.V.I.S/#interface)　·　[Primeiros passos](#primeiros-passos)　·　[Guia técnico](#desenvolvimento)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/interface/ultron.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/interface/jarvis.png">
  <img src="docs/interface/ultron.png" width="100%" alt="Tela inicial do Jarvis no Windows. À esquerda, o reator acompanha a voz. À direita ficam CPU, memória, janelas, celular e música.">
</picture>

<sub>Interface do Windows com dados de demonstração · <a href="docs/interface/jarvis.png">Ver Jarvis em azul</a> · <a href="docs/interface/ultron.png">Ver Ultron em vermelho</a></sub>

</div>

## O que o Jarvis faz

Diga **“Jarvis, abrir calculadora”** para experimentar um comando local. Para organizar a área de trabalho pelo celular, escolha um monitor, arraste cada janela para uma posição e confirme. O Windows aplica a disposição escolhida.

| Recurso | O que você pode fazer |
| --- | --- |
| **Voz em português** | Ativar o assistente por voz, dar comandos e ouvir respostas. O reator acompanha a intensidade da fala. |
| **Aplicativos e janelas** | Abrir aplicativos, alternar entre janelas e distribuí-las pelos monitores em colunas ou quadrantes. |
| **Música** | Consultar a faixa atual, pausar, retomar e avançar pelo PC ou pelo Android. |
| **Desempenho** | Acompanhar CPU e memória, consultar processos e visualizar os sensores disponíveis no computador. |
| **Modo de jogo** | Exibir oito métricas em um painel flutuante, arrastá-lo para um canto da tela e exportar amostras em CSV. O Jarvis reduz as animações e limita a transmissão do PC para o celular a 10 FPS durante a partida. Os aplicativos continuam abertos. |
| **Agenda e e-mail** | Consultar os próximos sete dias no início, arrastar compromissos no quadro e abrir o calendário completo. Ouvir um resumo das mensagens de uma conta conectada. |
| **Celular** | Ver a bateria e o armazenamento do aparelho, localizar o celular pelo som e usar o espelhamento com as permissões necessárias. |
| **Temas** | Escolher **Jarvis** ou **Ultron** no PC. O Android pareado acompanha as cores do painel, do reator, do logo e do widget de agenda. |

## Primeiros passos

1. **No Windows**, [baixe o executável portátil](https://R4faelMendes.github.io/J.A.R.V.I.S/) e abra o Jarvis. Use o Windows 10 (compilação 19041 ou superior) ou o Windows 11 de 64 bits. O runtime .NET já vem incluído.
2. **Prepare a voz** em Configurações. Instale os modelos, teste o microfone e reinicie o Jarvis para iniciar a escuta local.
3. **No Android**, instale o APK da [página de versões](https://github.com/R4faelMendes/J.A.R.V.I.S/releases). Para o primeiro pareamento, conecte os dois dispositivos à mesma rede Wi-Fi.
4. **No PC**, clique em **Parear celular**. Leia o QR code pelo aplicativo e confirme o pareamento. Mantenha o Jarvis aberto no computador para usar os controles remotos.

> **Atualizar pelo celular**
>
> Em **Mais → Configurações → Procurar atualizações**, o aplicativo verifica se o PC pareado oferece um APK mais recente. O Android pede confirmação antes de instalar. Se o PC não tiver o pacote, consulte as [versões publicadas](https://github.com/R4faelMendes/J.A.R.V.I.S/releases).

## Voz, privacidade e integrações

Vosk detecta a ativação, Whisper transcreve a fala e Piper sintetiza as respostas. Depois da instalação dos modelos, os comandos locais funcionam sem uma chave de IA. A agenda local também funciona sem conta.

A conversa com **Gemini, Groq ou OpenRouter** é opcional e começa desativada. Ao ativá-la, o texto da conversa pode sair do computador. As chaves ficam protegidas pelo DPAPI do Windows. E-mail, serviços de IA e outras integrações online dependem de rede e das permissões da conta.

<details>
<summary>Como conectar o Gmail sem Google Cloud?</summary>

1. Ative a [verificação em duas etapas](https://myaccount.google.com/signinoptions/two-step-verification).
2. [Crie uma senha de app](https://myaccount.google.com/apppasswords) para o Jarvis.
3. No Jarvis, abra **E-mails**, informe o endereço completo, cole a senha de app e clique em **Conectar**.

Use apenas a senha de app. O Jarvis a protege no Windows e abre a caixa de entrada em modo de leitura. [Algumas contas não permitem senhas de app](https://support.google.com/accounts/answer/185833?hl=pt-BR).

</details>

<details>
<summary>Onde ficam os modelos de voz?</summary>

A instalação local usa `%LocalAppData%\Jarvis\models`. Durante o desenvolvimento, o projeto também reconhece a pasta `models` na raiz do repositório.

```text
models/
├── vosk-model-small-pt-0.3/       # extraído: final.mdl, mfcc.conf, Gr.fst, HCLr.fst, ivector/
├── ggml-tiny.bin                 # Whisper; ggml-base.bin é opcional
├── piper/
│   └── piper.exe                 # junto das bibliotecas do Piper
└── piper-voices/
    ├── pt_BR-faber-medium.onnx
    └── pt_BR-faber-medium.onnx.json
```

Consulte `Jarvis.Voice`, os [modelos Vosk](https://alphacephei.com/vosk/models) e os cartões em [docs/voices](docs/voices/). Cada ferramenta/modelo mantém sua licença. O pacote não inclui modelos, dados pessoais, bancos, tokens de contas ou certificados privados.

</details>

## Desenvolvimento

<details>
<summary><strong>Arquitetura e mapa dos projetos</strong></summary>

### Arquitetura

Desktop em **.NET 8 + WPF + CommunityToolkit.Mvvm**; companheiro em **.NET MAUI**. Contratos compartilhados no Core, SQLite para persistência e DPAPI para segredos no Windows.

| Projeto | Responsabilidade |
| --- | --- |
| `Jarvis.Core` | Contratos, configurações e paletas de cores |
| `Jarvis.Desktop` | Interface WPF, composição, bandeja e overlay |
| `Jarvis.Mobile` | Companheiro MAUI, pareamento e conexão |
| `Jarvis.Voice` | Captura, ativação, reconhecimento e síntese |
| `Jarvis.System` | Windows, aplicativos, janelas, mídia e telemetria no namespace `Jarvis.Sistema` |
| `Jarvis.Ai` | Intenções locais, serviços de e-mail e conectores de IA |
| `Jarvis.Server` | Servidor embutido, comunicação e pareamento |
| `Jarvis.Data` | SQLite, rotinas e persistência |
| `Jarvis.Info` | Clima e notícias |
| `Jarvis.Rendering.Shared` | Renderização compartilhada do reator |
| `tests/` | Testes de regras, interface e integrações |

</details>

## Compilar e testar

<details>
<summary><strong>Ambiente, comandos e executável portátil</strong></summary>


Para compilar no Windows, use Git e o SDK **.NET 8 atualizado**. Para Android, instale o workload `maui-android`, JDK 17 e Android SDK com plataforma 34 e build-tools 34.0.0. Para todos os alvos Windows do MAUI, instale também `maui-windows`.

```powershell
git clone https://github.com/R4faelMendes/J.A.R.V.I.S.git
cd J.A.R.V.I.S

# Desktop
dotnet build src/Jarvis.Desktop/Jarvis.Desktop.csproj -c Release

# Testes
dotnet test tests/Jarvis.Tests/Jarvis.Tests.csproj -c Release
dotnet test tests/Jarvis.Mobile.Tests/Jarvis.Mobile.Tests.csproj -c Release

# Solução completa (exige todos os workloads dos alvos MAUI)
dotnet build Jarvis.sln -c Release
dotnet test Jarvis.sln -c Release
```

`Directory.Build.props` tenta detectar os caminhos da instalação original e fixa uma revisão do SDK Windows compatível com o MVVM Toolkit. Em outra máquina, configure os caminhos locais:

```powershell
$env:AndroidSdkDirectory = 'C:\Android\Sdk'
$env:JavaSdkDirectory = 'C:\Program Files\Microsoft' # contém bin\java.exe
dotnet build src/Jarvis.Mobile/Jarvis.Mobile.csproj -f net8.0-android -c Release
```

Testes de voz e integrações dependem de modelos, áudio, permissões e serviços da máquina. Uma compilação bem-sucedida não garante essas integrações.

#### Executável na raiz

```powershell
./scripts/Publicar-Desktop.ps1
```

Gera **`Jarvis.Desktop.exe` na raiz** e uma cópia em `artifacts/release/`, com runtime e bibliotecas nativas incluídos. O binário gerado fica fora do Git. O script e o perfil de publicação são versionados. Os downloads ficam em [Releases](https://github.com/R4faelMendes/J.A.R.V.I.S/releases).

</details>

## Publicação e atualizações

A branch `main` contém o código em desenvolvimento. Um push nessa branch aciona a publicação do [site](https://R4faelMendes.github.io/J.A.R.V.I.S/). O site busca o pacote estável mais recente de cada plataforma e exibe o histórico de versões do Android.

Os instaladores são distribuídos em [GitHub Releases](https://github.com/R4faelMendes/J.A.R.V.I.S/releases). A publicação dos binários usa uma tag `v*` ou a execução manual do workflow de lançamento. Veja o [guia de distribuição](docs/distribuicao.md).

## Contribuir

Leia as [orientações do projeto](AGENTS.md). Para [relatar um problema](https://github.com/R4faelMendes/J.A.R.V.I.S/issues), informe a plataforma, a versão, o que você esperava e os passos para reproduzir a falha. Remova dados pessoais, códigos de pareamento e credenciais de capturas e logs.
