# Deployment Guide - FCA MAUI Desktop App

Este guia descreve como compilar, publicar e distribuir o aplicativo FCA para Windows Desktop.

## Requisitos

- .NET 10 SDK
- Visual Studio 2022 (17.8+) com workload "MAUI"
- Windows 10 versao 1809 (build 17763) ou superior

## Configuracao do Projeto

O projeto esta configurado com as seguintes opcoes:

| Propriedade | Valor |
|-------------|-------|
| Target Framework | `net10.0-windows10.0.19041.0` |
| Windows Package Type | `None` (Unpackaged) |
| Min Windows Version | 10.0.17763.0 |
| Application ID | `com.companyname.fca_mauiapp` |

---

## Opcoes de Publicacao

### 1. Build de Desenvolvimento

Para compilar e testar localmente:

```bash
cd FCA_MauiApp
dotnet build -f net10.0-windows10.0.19041.0 -c Debug
```

Saida: `bin\Debug\net10.0-windows10.0.19041.0\`

---

### 2. Publicacao Basica (Pasta com Arquivos)

Gera uma pasta com o executavel e todas as dependencias:

```bash
cd FCA_MauiApp
dotnet publish -f net10.0-windows10.0.19041.0 -c Release
```

Saida: `bin\Release\net10.0-windows10.0.19041.0\publish\`

**Vantagens:**
- Simples e rapido
- Facil de distribuir via ZIP

**Desvantagens:**
- Requer .NET Runtime instalado no cliente
- Muitos arquivos na pasta

---

### 3. Publicacao Self-Contained

Inclui o runtime .NET no pacote (nao requer .NET instalado no cliente):

```bash
cd FCA_MauiApp
dotnet publish -f net10.0-windows10.0.19041.0 -c Release --self-contained true
```

Para arquitetura especifica:

```bash
# Windows x64
dotnet publish -f net10.0-windows10.0.19041.0 -c Release --self-contained true -r win-x64

# Windows ARM64
dotnet publish -f net10.0-windows10.0.19041.0 -c Release --self-contained true -r win-arm64
```

**Vantagens:**
- Nao requer .NET instalado
- Funciona em qualquer Windows 10+

**Desvantagens:**
- Tamanho maior (~150-200 MB)

---

### 4. Publicacao Single-File

Gera um unico executavel com tudo embutido:

```bash
cd FCA_MauiApp
dotnet publish -f net10.0-windows10.0.19041.0 -c Release --self-contained true -r win-x64 -p:PublishSingleFile=true
```

**Vantagens:**
- Um unico arquivo .exe
- Facil distribuicao

**Desvantagens:**
- Tempo de inicializacao um pouco maior
- Tamanho grande

---

### 5. Publicacao Trimmed (Otimizada)

Remove codigo nao utilizado para reduzir o tamanho:

```bash
cd FCA_MauiApp
dotnet publish -f net10.0-windows10.0.19041.0 -c Release --self-contained true -r win-x64 -p:PublishTrimmed=true
```

> **Aviso:** O trimming pode remover codigo necessario em alguns casos. Teste bem antes de distribuir.

---

### 6. Publicacao MSIX (Microsoft Store)

Para gerar um pacote MSIX instalavel:

1. **Altere o `.csproj`:**

```xml
<PropertyGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'windows'">
    <WindowsPackageType>MSIX</WindowsPackageType>
</PropertyGroup>
```

2. **Gere o pacote:**

```bash
cd FCA_MauiApp
dotnet publish -f net10.0-windows10.0.19041.0 -c Release
```

3. **Assine o pacote** (requer certificado):

```bash
# Criar certificado de teste (desenvolvimento)
New-SelfSignedCertificate -Type Custom -Subject "CN=FCA Dev" -KeyUsage DigitalSignature -FriendlyName "FCA Dev Certificate" -CertStoreLocation "Cert:\CurrentUser\My"
```

---

## Comandos Rapidos

| Objetivo | Comando |
|----------|---------|
| Build Debug | `dotnet build -f net10.0-windows10.0.19041.0` |
| Build Release | `dotnet build -f net10.0-windows10.0.19041.0 -c Release` |
| Publish Basico | `dotnet publish -f net10.0-windows10.0.19041.0 -c Release` |
| Publish Self-Contained | `dotnet publish -f net10.0-windows10.0.19041.0 -c Release --self-contained -r win-x64` |
| Publish Single-File | `dotnet publish -f net10.0-windows10.0.19041.0 -c Release --self-contained -r win-x64 -p:PublishSingleFile=true` |

---

## Estrutura de Saida

Apos `dotnet publish`, os arquivos estarao em:

```
FCA_MauiApp/
└── bin/
    └── Release/
        └── net10.0-windows10.0.19041.0/
            └── win-x64/
                └── publish/
                    ├── FCA_MauiApp.exe      # Executavel principal
                    ├── FCA_MauiApp.dll      # Assembly principal
                    ├── appsettings.json     # Configuracoes (se houver)
                    └── ...                  # Outras dependencias
```

---

## Distribuicao

### Opcao A: ZIP Manual

1. Execute o comando de publish desejado
2. Compacte a pasta `publish/` em um arquivo ZIP
3. Distribua o ZIP para os usuarios

### Opcao B: Instalador com Inno Setup

1. Baixe o [Inno Setup](https://jrsoftware.org/isinfo.php)
2. Crie um script `.iss`:

```iss
[Setup]
AppName=FCA Desktop App
AppVersion=1.0
DefaultDirName={autopf}\FCA
DefaultGroupName=FCA
OutputBaseFilename=FCA_Setup
Compression=lzma
SolidCompression=yes

[Files]
Source: "bin\Release\net10.0-windows10.0.19041.0\win-x64\publish\*"; DestDir: "{app}"; Flags: recursesubdirs

[Icons]
Name: "{group}\FCA Desktop App"; Filename: "{app}\FCA_MauiApp.exe"
Name: "{commondesktop}\FCA Desktop App"; Filename: "{app}\FCA_MauiApp.exe"
```

3. Compile o script para gerar o instalador `.exe`

### Opcao C: WiX Toolset

Para criar instaladores MSI profissionais, use o [WiX Toolset](https://wixtoolset.org/).

---

## Troubleshooting

### Erro: "Windows App SDK not found"

```bash
# Instale o Windows App SDK
winget install Microsoft.WindowsAppSDK
```

### Erro: "Certificate not found" (MSIX)

Para desenvolvimento, use um certificado de teste:

```powershell
$cert = New-SelfSignedCertificate -Type Custom -Subject "CN=FCA Dev" -KeyUsage DigitalSignature -FriendlyName "FCA Dev" -CertStoreLocation "Cert:\CurrentUser\My" -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")
```

### App nao inicia no cliente

1. Verifique se o Windows 10 versao 1809+ esta instalado
2. Para builds nao self-contained, instale o .NET 10 Runtime
3. Verifique os logs em `%LOCALAPPDATA%\FCA_MauiApp\Logs\`

---

## Variaveis de Ambiente

| Variavel | Descricao |
|----------|-----------|
| `DOTNET_ENVIRONMENT` | Define o ambiente (Development, Production) |
| `FCA_API_URL` | URL base da API (se configuravel) |

---

## Checklist de Release

- [ ] Atualizar versao em `FCA_MauiApp.csproj` (`ApplicationDisplayVersion` e `ApplicationVersion`)
- [ ] Executar testes
- [ ] Build Release sem erros
- [ ] Testar em maquina limpa (sem SDK instalado)
- [ ] Gerar instalador ou ZIP
- [ ] Documentar mudancas no CHANGELOG
