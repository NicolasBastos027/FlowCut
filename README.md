# 🌊 FlowCut

**Corte as pausas. Preserve o conteúdo.**

O FlowCut é um aplicativo portátil para Windows que detecta e remove automaticamente trechos silenciosos de arquivos MP3. Desenvolvido em C# e WPF, conta com uma interface inspirada no Liquid Glass e foi pensado para agilizar a edição de narrações, podcasts, aulas e outros áudios.

## ✨ Funcionalidades

- Detecção de silêncios no início, meio e fim do áudio.
- Ajuste do limite de silêncio em decibéis (dB).
- Configuração da duração mínima das pausas, de 0,2 a 3 segundos.
- Preservação de 70 ms em cada borda das falas adjacentes aos cortes.
- Visualização da onda sonora com os cortes destacados em lilás.
- Comparação entre áudio original e prévia editada, com reprodução e navegação pela onda.
- Importação de MP3 por seleção de arquivo ou arrastar e soltar.
- Estimativa da duração final e do tempo removido.
- Exportação de uma nova cópia em MP3, sem sobrescrever o original.
- Processamento offline, sem FFmpeg e sem downloads adicionais.

## 📥 Download

Quando houver uma versão publicada, baixe o executável na página de [Releases](https://github.com/NicolasBastos027/FlowCut/releases). O aplicativo pode ser executado diretamente, sem instalador.

Também é possível compilar o projeto seguindo as instruções abaixo.

## 🚀 Como usar

1. Abra o FlowCut.
2. Importe ou arraste um arquivo MP3 para a janela.
3. Ajuste a pausa mínima e o limite de silêncio. Os trechos que serão removidos aparecem em lilás.
4. Ouça o original e a prévia para conferir o resultado.
5. Clique em **Salvar novo MP3** e escolha um nome e uma pasta para a nova cópia.

Por padrão, o FlowCut considera pausas de pelo menos 0,5 segundo abaixo de -40 dBFS. Se sons baixos ou finais de palavras estiverem sendo cortados, diminua o limite de silêncio ou aumente a duração mínima.

## 💻 Requisitos

- Windows 10 ou 11 de 64 bits.
- .NET Framework 4.8.
- Windows Media Foundation e recursos multimídia disponíveis. Nas edições Windows N, pode ser necessário habilitar o Media Feature Pack.

A saída é recodificada em MP3 estéreo de 44,1 kHz, com taxa de bits alvo de 192 kbps, conforme os codecs disponíveis no Windows. Capas, etiquetas e demais metadados do original não são preservados na cópia exportada.

## 🔒 Privacidade

O processamento do áudio ocorre no computador. O programa não possui integração com serviços de download, upload ou telemetria. Ele cria cópias temporárias dos áudios para análise e prévia e tenta removê-las ao fechar. Uma interrupção inesperada pode deixar arquivos temporários na pasta de arquivos temporários do Windows.

## 🛠️ Tecnologias

- C# e WPF
- .NET Framework 4.8
- Windows Media Foundation
- Componentes de NAudio 1.10.0, compilados junto com o aplicativo

Os avisos de terceiros estão em [NAudio-license.txt](NAudio-license.txt) e podem ser consultados em **Sobre** no aplicativo.

## 🔧 Compilação

No Windows, instale o SDK do .NET 8 ou posterior e o .NET Framework 4.8 Developer Pack. Abra a pasta do repositório e execute:

```powershell
dotnet build FlowCut.csproj -c Release
```

O executável será gerado em `bin/Release/net48/FlowCut.exe`. Também é possível executar `build.cmd`.

A interface usa XAML incorporado ao executável. Os componentes de áudio necessários estão no código-fonte da pasta `NAudio`.

## 👨‍💻 Desenvolvedor

Criado por [@NicolasBastos027](https://github.com/NicolasBastos027).

Se encontrar um problema, abra uma [issue](https://github.com/NicolasBastos027/FlowCut/issues), informe a versão do Windows e descreva como reproduzir o erro. Evite publicar gravações privadas ou outros dados pessoais.
