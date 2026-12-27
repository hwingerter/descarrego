<<<<<<< HEAD
# descarrego
Controle e descarrego de fotos do celular para qualquer dispositivo.
=======
# Descarrego

Programa para Windows que lista as imagens de um celular Android ou iPhone ligado pelo cabo USB, ou de uma pasta do computador, e copia as escolhidas para a pasta de destino. Ele só lê e copia: não há, no código, nenhuma operação que apague ou altere as fotos originais.

## Como executar

```powershell
dotnet run --project src/FotosCelular.App
```

O atalho da área de trabalho abre a versão publicada em `publicado`. Depois de mudar o código, feche o programa e gere-a de novo:

```powershell
dotnet publish src/FotosCelular.App -c Release -o publicado
```

Para ver a tela sem celular, com imagens fictícias:

```powershell
dotnet run --project src/FotosCelular.App -- --demo
```

Para rodar os testes:

```powershell
dotnet test
```

## Gerar o instalador

```powershell
powershell -ExecutionPolicy Bypass -File instalador\gerar-instalador.ps1
```

O arquivo `.msi` sai em `instalador\saida`. Ele leva o .NET junto, instala só para o usuário atual, sem senha de administrador, e cria ícones na área de trabalho e no menu Iniciar. Serve para Windows 10 e 11 de 64 bits.

Antes de gerar uma versão nova, aumente `Version` em `Directory.Build.props`. Assim o novo instalador substitui a versão anterior no outro computador.
## Preparar o celular

- **Android:** ligue o cabo, desbloqueie a tela e, no aviso do USB, escolha "Transferência de arquivos".
- **iPhone:** desbloqueie e toque em "Confiar". O Windows precisa do aplicativo Dispositivos Apple (Microsoft Store) para reconhecer o aparelho. Fotos que estão só no iCloud precisam ser baixadas no iPhone antes.

## Buscar no computador

Em "Computador", escolha a pasta em que as fotos estão. As subpastas entram na busca, e a última pasta escolhida é lembrada. A data de cada foto vem do nome do arquivo ou, se ele não tiver data, da última alteração.

## Como o projeto está organizado

O programa se chamava "Fotos do celular". Os nomes internos (pastas do código, `FotosCelular.*` e a pasta de preferências) continuam os mesmos, para não perder a configuração de quem já usa.

| Projeto | Responsabilidade |
| --- | --- |
| `src/FotosCelular.Core` | Regras: cópia segura, reconhecimento de fotos já copiadas, datas. Não depende de tela nem de USB. |
| `src/FotosCelular.Dispositivos` | Acesso ao celular pela API Windows Portable Devices, com a biblioteca MediaDevices. |
| `src/FotosCelular.App` | Tela em WPF, no padrão MVVM. |
| `tests/FotosCelular.Tests` | Testes automáticos, com um celular simulado. |

A versão do .NET fica em um só lugar: `VersaoDotNet`, em `Directory.Build.props`.

## Lista, ordem e busca por data

"Lista" mostra só os nomes dos arquivos, agrupados por dia; em verde estão os que já foram copiados. As fotos podem ser ordenadas das mais novas para as mais antigas ou o contrário, e filtradas no painel "Datas": escolha um dia da lista ou use "Buscar um período", com as duas datas incluídas. O que o filtro esconde sai da seleção, para que só se copie o que está à vista.

## Selecionar

A foto só é marcada para cópia na caixa ao lado dela. Um clique na foto apenas a destaca e mostra os detalhes.

## Detalhes da foto

O painel da direita mostra nome, data, hora, tamanho e situação da última foto clicada, ou da que está em foco pelo teclado. Ali também ficam a pasta de destino, o andamento e o botão de cópia. "Sobre", no cabeçalho, mostra os direitos autorais.

## Ver a foto ampliada

Dê um duplo clique na foto, ou tecle Enter com ela em foco. As setas passam para a anterior e a próxima, e Esc fecha. A seleção não muda.

## Se der erro

Um erro não previsto é mostrado em uma mensagem e gravado em `%LOCALAPPDATA%\FotosCelular\erros.log`.

## Regras de cópia

- Um arquivo existente nunca é sobrescrito. Se o nome já existir com outro conteúdo, a foto vira `nome (2).jpg`.
- "Já no computador" (ou "Já no destino", ao buscar no computador) quer dizer que há, na pasta de destino, um arquivo com o mesmo nome e o mesmo tamanho. Subpastas do destino não são consultadas.
- A cópia é feita com um nome provisório e só recebe o nome final se o tamanho conferir.

## Limites desta versão

- Só imagens; vídeos não aparecem.
- No Android são lidas as pastas `DCIM` e `Pictures`. Imagens recebidas pelo WhatsApp costumam ficar em outra pasta e não aparecem.
- Fotos HEIC são copiadas sem conversão. Sem miniatura fornecida pelo celular, a tela mostra o nome do arquivo.
- Com dois celulares do mesmo tipo ligados, é usado o primeiro que o Windows informar.
>>>>>>> a0706b4 (Primeira versão do Descarrego)
