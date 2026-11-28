# VIctory Installer & Organizer (GTA VI)

[![Release](https://img.shields.io/github/v/release/ruffghanor20/VIctory_instaler_and_Organizer?style=for-the-badge)](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer/releases)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-blue?style=for-the-badge)](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer)
[![Framework](https://img.shields.io/badge/.NET-9.0%20WPF-purple?style=for-the-badge)](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer)
[![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)](LICENSE)

Instalador e otimizador automático para emulação de **Grand Theft Auto VI** (build Xbox Scarlett) no Windows via **VIctory & XCL**. O utilitário identifica sua GPU em tempo real, permite escolher entre os principais motores e forks da comunidade (com exibição clara de progresso) e configura atalhos e parâmetros D3D12/VRAM ideais para o seu hardware.

---

## 🚀 Motores e Repositórios Suportados

| Emulador / Fork | Fabricante | Progresso | Destaques Técnicos | Repositório |
|---|:---:|:---:|---|---|
| **VIctory: Ruffghanor Edition** | **AMD & NVIDIA** | **95.0%** | **Edição Universal Híbrida All-in-One**: Fusão completa de todos os forks. Inclui pipelines adaptativos para NVIDIA (Tapin + Ada/Ampere) e AMD (Belobug CBV + FSR 3 FrameGen), instruções de console e Dynamic RAM Shield anti-0x8007000E. | [ruffghanor20/VIctory-Ruffghanor](https://github.com/ruffghanor20/VIctory-Ruffghanor) |
| **VIctory Tapin** (crbns) | NVIDIA | **92.0%** | Especialmente afinado para GPUs de **8 GB VRAM** (RTX 3070/3060/4060). Streaming estável sem texturas cinzas/pretas, ReBAR buffers e static-samplers. | [crbns/victory-tapin](https://github.com/crbns/victory-tapin) |
| **VIctory Tommy** (Belobug-AMD) | AMD | **90.0%** | Leitura direta de Constant Buffers, patch de memória RAM para 16GB, evicção dinâmica de texturas e teto de 256MB para streaming. | [DesignWithTommy/VIctory-Belobug-AMD](https://github.com/DesignWithTommy/VIctory-Belobug-AMD) |
| **VIctory NVIDIA** (trustno1) | NVIDIA | **90.0%** | Otimizado para arquiteturas Ada/Ampere com **12GB+ de VRAM** (RTX 3080/4070/4080/4090). Bypass de pipelines e alto throughput GPU. | [trustno1-coder/VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA) |
| **VIctory DexNom** (DexNom) | AMD | **77.4%** | Implementação de upscaling adaptativo AMD FSR 3 e geração de quadros (Frame Generation) para placas Radeon RX séries 5000/6000. | [DexNom/VIctory](https://github.com/DexNom/VIctory) |
| **XCL Core** (xcl-dev) | AMD / Universal | **35.0%** | Camada base de instruções x86-64 do console Xbox Scarlett. Ideal para testes de compatibilidade inicial e análise de chamadas de kernel. | [xcl-dev/xcl](https://github.com/xcl-dev/xcl) |

---

## ⚡ Recursos do Instalador

- **Detecção Nativa de GPU via Driver:** Identifica diretamente o nome real da sua placa de vídeo e quantidade de VRAM (`EnumDisplayDevices`), sem depender de serviços externos ou WMI.
- **Seleção Dinâmica com Barra de Progresso:** Alterne entre os 5 motores e veja a taxa de progresso em tempo real, links oficiais e configurações aplicadas.
- **Prevenção contra Crash de Memória (0x8007000E):** Scripts pré-configurados com limites rígidos de janelas soltas (`VICTORY_WINDOW_BUDGET_MB=256`), varredura ativa de texturas (`VICTORY_TEXTURE_SWEEP=whole`) e pool de prelúdios.
- **Configuração de Atalho Automática:** Cria o arquivo executável `.bat` otimizado e o atalho na sua Área de Trabalho com o ícone oficial do GTA VI.

---

## 🎮 Como Usar

1. Baixe a versão mais recente em [Releases](https://github.com/ruffghanor20/VIctory_instaler_and_Organizer/releases).
2. Abra o `Instalador_GTA_VI.exe`.
3. Verifique a placa de vídeo detectada e escolha o motor desejado no menu suspenso.
4. Selecione a pasta onde se encontra o jogo (`game_scarlett_master.exe`).
5. Clique em **⭐ INSTALAR E CRIAR ATALHO NO DESKTOP**.
6. Pronto! Inicie pelo atalho criado ou pelo botão **🚀 JOGAR AGORA**.

---

## 🛠️ Compilação a partir do Código-Fonte

Requisitos:
- [.NET 9.0 SDK](https://dotnet.microsoft.com/)
- Windows 10/11 x64

```powershell
# Restaurar e compilar
dotnet restore
dotnet build -c Release

# Publicar binário único auto-contido
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```

---

## 📄 Licença

Distribuído sob a licença [MIT](LICENSE).
