# VIctory Installer & Organizer

[![Release](https://img.shields.io/github/v/release/ruffghanor20/VIctory_instaler_and_Organizer?style=for-the-badge)](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer/releases)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-blue?style=for-the-badge)](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer)
[![Framework](https://img.shields.io/badge/.NET-9.0%20WPF-purple?style=for-the-badge)](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer)
[![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)](LICENSE)

Utilitário de configuração e instalação automatizada para o emulador **VIctory** em plataformas Windows x64. O assistente realiza detecção automática da placa de vídeo (AMD Radeon vs NVIDIA GeForce), aplica os binários adequados com otimizações de memória/D3D12, configura o script de execução e cria o atalho no Desktop.

---

## Recursos

- **Detecção Automática de GPU:** Identifica se o hardware é AMD Radeon ou NVIDIA GeForce para aplicar o binário com os parâmetros corretos.
- **Gerenciamento de Memória:** Configurações pré-definidas para controle de alocação D3D12, limites de janelas de streaming e pré-compilação de shaders.
- **Validação de Diretório:** Verifica a presença do executável alvo no diretório selecionado.
- **Automação de Atalho:** Gera o script de execução e o atalho na Área de Trabalho com 1 clique.

---

## Como Usar

1. Baixe o executável `Instalador_GTA_VI.exe` na aba de [Releases](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer/releases).
2. Execute o instalador no Windows.
3. Confirme o modelo de GPU detectado.
4. Selecione a pasta onde se encontram os arquivos do jogo/aplicação.
5. Clique em **Instalar e Configurar**.
6. Utilize o atalho criado na Área de Trabalho ou clique em **Jogar Agora**.

---

## Compilação a partir do Código-Fonte

Requisitos:
- .NET 9.0 SDK
- Windows 10/11 x64

```powershell
# Restaurar e compilar
dotnet restore
dotnet build -c Release

# Publicar binário único
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./dist
```

---

## Licença

Distribuído sob a licença [MIT](LICENSE).
