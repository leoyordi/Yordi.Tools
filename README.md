# Yordi.Tools

O que o .NET não resolve em uma linha e quase todo programa precisa. Alvo: `net10.0`. Única dependência: `Microsoft.Extensions.Logging.Abstractions`.

> **A 2.0 é uma biblioteca nova com o nome da antiga.** Não mantém a API nem lê o que a `Cripto` da 1.x cifrou. Quem usa `Yordi.EntityMultiSQL` ou `Yordi.Controls` deve ficar na 1.x: o NuGet aceita instalar a 2.0 junto, mas o projeto não compila. A 1.x está no ramo [`1.x`](https://github.com/leoyordi/Yordi.Tools/tree/1.x).

| Peça | Para quê |
|---|---|
| `ArquivoJson<T>` | Configuração em arquivo. Grava por inteiro ou nada; arquivo estragado é erro, não "não existe" |
| `Json` | `ToJson()`, `Json.De<T>()` e `Json.Opcoes`: enum pelo nome, acento legível, comentário aceito |
| `Arquivos` | `LeTexto` descobre a codificação (até a do Windows antigo); `GravaTexto` é o seguro acima; `Caminho` conta da pasta do programa |
| `LogEmArquivo` | Log do .NET (`ILogger`) em arquivo diário, com limpeza dos velhos |
| `Cripto` | Cifra texto com senha: AES-GCM, chave por PBKDF2 |
| `Enums` | `valor.Descricao()` e `Enums.Lista<T>()` para ComboBox |
| `Brasilia` | `Brasilia.Agora`, em qualquer fuso de máquina |

## Uso

```csharp
var arquivo = new ArquivoJson<Config>(@"Configs\config.json");   // relativo conta da pasta do programa, não da corrente
var config = arquivo.Le() ?? new();                              // nulo só se não existe
arquivo.Grava(config);

builder.Logging.AddArquivo(o => o.DiasGuardados = 60);           // Logs\MeuPrograma_2026-12-28.log
```

Sem contêiner: `LoggerFactory.Create(b => b.AddArquivo())`, do pacote `Microsoft.Extensions.Logging`.

## O log

- Quem registra não espera o disco. `LogCritical` é a exceção: só volta depois de gravado, porque costuma ser a última linha. Registre com ele no `AppDomain.UnhandledException`.
- Ao encerrar o programa, o que está na fila é gravado, mesmo sem `Dispose`.
- Com o disco parado, guarda 10 mil linhas e insiste. O que passar disso se perde, e o log diz quantas foram.
- `Exception.Data` sai junto. Só a primeira linha de um registro começa na margem.

## O que saiu da 1.x, e o que usar

| Era | Agora |
|---|---|
| `Chave`, atributos, `CommonColumns`, `Basico`, `ControleAlteracao`, `DBConfig` | Ficam na 1.x, com o `Yordi.EntityMultiSQL` |
| `EventBaseClass` | `ILogger` para mensagem e erro; `IProgress<T>` para progresso |
| `Logger`, `LoggerYordi` | `ILogger` com `AddArquivo` |
| `RepositorioFile`, `FileRepository` | `ArquivoJson<T>` |
| `FileTools.Combina`, `ArquivoExiste`, `CriaDiretorio`, `NomeArquivo`... | `Path`, `File` e `Directory` |
| `Conversores.ToInt`, `ToDecimal`, `ToBool` | `int.TryParse(texto, out var n)`. Com casas decimais, diga a cultura: a 1.x lia `"1.5"` como 15 em Windows em português |
| `DataPadrao.Maquina` | `DateTime.Now` |
| `bytes.FindIndex(padrao)` | `bytes.AsSpan().IndexOf(padrao)` |
| `ValidaObjetos.IsIP`, `IsURL` | `IPAddress.TryParse`, `Uri.TryCreate` |
| `SenhaNova` | `RandomNumberGenerator.GetString` |
| `Rede`, `SocketExtensions`, CPF, CNPJ, e-mail, telefone | nada: quase sem uso. Voltam quando um projeto precisar |

Para entrar aqui, uma peça precisa das duas coisas: o .NET não a resolver em uma linha, e mais de um projeto usar.

Licença MIT.
