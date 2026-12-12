<div align="center">

<img src="docs/assets/icon.png" alt="Logo do OrbisExtract" width="112" />

# OrbisExtract

Extrai PKGs de PS4 no Windows, Linux e Android.<br>
Selecione o jogo e os updates juntos e receba o jogo atualizado em uma pasta só.

[![Versão](https://img.shields.io/github/v/release/flugeru/OrbisExtract)](https://github.com/flugeru/OrbisExtract/releases/latest)
[![Licença](https://img.shields.io/github/license/flugeru/OrbisExtract)](LICENSE)

[English](README.md) · Português (Brasil)

<br>

<img src="docs/assets/screenshots/pt-BR/god-of-war-3-04-completed.png" alt="OrbisExtract depois de extrair God of War III Remastered com o patch v1.02" width="860" />

</div>

## O que ele faz

O OrbisExtract abre arquivos `.pkg` de PS4 e grava o conteúdo em uma pasta. Ele nunca altera o PKG original, funciona offline e mostra título, versão, Content ID e capa antes de você extrair qualquer coisa.

O que mais pesa são os updates. Se você selecionar o jogo base e os patches de uma vez, o OrbisExtract lê as versões, descobre a ordem e aplica cada um por cima do base. A extração da captura é do God of War III Remastered (base `CUSA01623` mais o patch `v1.02`): 6.262 arquivos, 47,4 GB, cerca de 9 minutos em uma CPU de 12 threads com SSD NVMe.

Fora isso:

- Dá para extrair vários jogos ao mesmo tempo, cada um com seus updates.
- Você pode pausar ou cancelar a qualquer momento.
- Toda extração fica num registro local, com o relatório dela.
- Um medidor pequeno mostra quanto de CPU, memória e disco o próprio OrbisExtract está usando enquanto trabalha.
- A interface vem em 12 idiomas e tem tema escuro e tema noite.

## Download

[Última versão](https://github.com/flugeru/OrbisExtract/releases/latest) · [Todas as versões](https://github.com/flugeru/OrbisExtract/releases) · [Builds de teste](https://github.com/flugeru/OrbisExtract/actions/workflows/android-apk.yml)

| Plataforma | Formato |
|---|---|
| Windows x64 | Instalador ou zip portátil |
| Linux x64 | AppImage |
| Android 7.0+ | APK |

O instalador do Windows atualiza uma instalação existente no lugar e leva tudo o que o app precisa, então não há .NET separado para instalar. Ele pede direitos de administrador, como toda instalação em Arquivos de Programas.

[Site](https://flugeru.github.io/OrbisExtract/) · [Suporte](https://flugeru.github.io/OrbisExtract/support.html) · [Privacidade](https://flugeru.github.io/OrbisExtract/privacy-policy.html) · [Termos](https://flugeru.github.io/OrbisExtract/terms.html)

## Como usar

Abra o app, escolha os arquivos `.pkg`, escolha a pasta de destino e aperte Extrair. Para um jogo com updates, selecione o jogo base e todos os updates na mesma seleção. A lista suspensa abaixo alterna a prévia entre os pacotes escolhidos.

<p align="center"><img src="docs/assets/screenshots/pt-BR/god-of-war-3-02-packages.png" alt="Jogo base e patch selecionados, com a capa e os metadados do jogo base" width="760" /></p>

Durante a extração você acompanha o progresso, um registro passo a passo e o medidor de desempenho. O jogo base sai primeiro e o update é aplicado depois, no mesmo destino.

<p align="center"><img src="docs/assets/screenshots/pt-BR/god-of-war-3-03-extracting.png" alt="Extração em andamento, em 17 por cento" width="760" /></p>

Ao terminar, a pasta tem o jogo já com o update aplicado. O ícone de lista no canto superior direito abre o registro de extrações.

<details>
<summary>Registro de extrações</summary>

<p align="center"><img src="docs/assets/screenshots/pt-BR/god-of-war-3-05-history.png" alt="Registro de extrações com duas execuções concluídas" width="760" /></p>

</details>

## O que ele não faz

- Updates delta binários não são suportados. Eles precisam ser reconstruídos e não podem ser aplicados como arquivos comuns.
- PKGs criptografados que exigem passcode não são suportados nesta versão.
- Os updates precisam ter versões distintas e válidas para a ordem ser definida.
- Use dumps de jogos que são seus.

Testado com o [GRport](https://github.com/qnfn/GRport) (Gravity Rush 2) e o port de God of War III.

## Compilar

Desktop e testes pedem o .NET SDK 8. Android pede o .NET SDK 10, o workload `android`, Java 17 e o Android SDK 36.

```sh
dotnet restore OrbisExtract.sln
dotnet build OrbisExtract.sln -c Release
dotnet test OrbisExtract.sln -c Release --no-restore
python tests/check_android_updates.py
```

| Saída | Comando |
|---|---|
| Windows | `powershell -ExecutionPolicy Bypass -File scripts/publish-windows.ps1` |
| Instalador do Windows | `powershell -ExecutionPolicy Bypass -File scripts/build-installer.ps1` (precisa do Inno Setup 6 e publica o app antes; o instalador antigo em Rust é `scripts/build-installer-rust.ps1`) |
| Linux | `bash scripts/publish-linux.sh` |
| AppImage, depois do build Linux | `bash scripts/build-appimage.sh` (precisa do `appimagetool`) |
| Android | `bash scripts/publish-android.sh` |

## Análises, créditos e licença

Relatórios do VirusTotal dos arquivos da [versão 1.0.5](https://github.com/flugeru/OrbisExtract/releases/tag/1.0.5):

| Arquivo | Relatório |
|---|---|
| Instalador Windows x64 (`.exe`) | [Ver relatório](https://www.virustotal.com/gui/file/94b6f166d2c0c149b89329e38a460dfe00d2145aa7ecdb261191cdec540c99f4) |
| Windows x64 portátil (`.zip`) | [Ver relatório](https://www.virustotal.com/gui/file/6f9f912d6c954bc14889597c4d38d1db73a3d50c008825f353a08d9ac3f7e3c4) |
| Linux x64 (`.AppImage`) | [Ver relatório](https://www.virustotal.com/gui/file/2c22cf4abe4ae947e8f1d9bbc12a295fc52433dc8d73e7155e5808dca85afa77) |
| Android (`.apk`) | [Ver relatório](https://www.virustotal.com/gui/file/57a954f70647d69031d938d49129ac6de9f932d45cf10787bdcad0ae5be45b87) |

- [OpenOrbis/LibOrbisPkg](https://github.com/OpenOrbis/LibOrbisPkg) lê os pacotes. Está incluída com alterações locais em `vendor/LibOrbisPkg/`, sob LGPL-3.0.
- [Avalonia UI](https://avaloniaui.net) desenha a interface (MIT).
- A interface usa a fonte Familjen Grotesk (SIL OFL).

O projeto é licenciado sob [GPL-3.0-only](LICENSE). Veja também os [avisos de terceiros](THIRD-PARTY-NOTICES.md) e o [aviso da licença MIT anterior](PRIOR-MIT-LICENSE-NOTICE.md).

## Política de assinatura de código

Assinatura de código gratuita fornecida pela [SignPath.io](https://signpath.io), certificado da [SignPath Foundation](https://signpath.org). Veja a [política de assinatura de código](CODE_SIGNING_POLICY.md) completa (em inglês): o que é assinado, quem aprova uma versão e a política de privacidade. A primeira versão assinada ainda não foi publicada.

[Como contribuir](CONTRIBUTING.md) · [Segurança](SECURITY.md)
