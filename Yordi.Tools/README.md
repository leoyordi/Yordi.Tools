# Yordi.Tools 1.x

![NuGet](https://img.shields.io/nuget/v/Yordi.Tools)

Utilitários .NET 8 para aplicações de negócio: classes base para POCO, atributos de mapeamento, eventos, log, arquivos, conversões, validações e rede. É a base de `Yordi.EntityMultiSQL` e `Yordi.Controls`.

> **1.x e 2.0 são bibliotecas diferentes com o mesmo nome.** A 2.0 não tem as classes de banco (`DBConfig`, `Chave`, `Basico`, atributos) nem `EventBaseClass`. Quem usa `Yordi.EntityMultiSQL` ou `Yordi.Controls` deve ficar na 1.x: o NuGet aceita instalar a 2.0 junto, mas o projeto não compila.

## Instalação

```bash
dotnet add package Yordi.Tools --version 1.0.23
```

Requer .NET 8 ou superior. Traz junto `Microsoft.Extensions.Logging` 8.0.1 e `System.Management` 8.0.0.

O código da 1.x fica no ramo [`1.x`](https://github.com/leoyordi/Yordi.Tools/tree/1.x).

---

## Para entidades de banco

São as peças que `Yordi.EntityMultiSQL` lê para montar o SQL. Os atributos e `POCOType` ficam no namespace `System`; o resto, em `Yordi.Tools`.

| Peça | Para quê |
|---|---|
| `[POCOtoDB(POCOType.CADASTRO)]` | Marca a classe como tabela |
| `[AutoIncrement]` | Coluna de autoincremento |
| `[BDIgnorar]` | Propriedade fora do banco |
| `[Tamanho("(18,4)")]` | Tamanho da coluna, com os parênteses |
| `[AutoInsertDate]`, `[AutoUpdateDate]` | Data preenchida pelo banco, quando ele permite |
| `[OnlyInsert]`, `[OnlyUpdate]` | Coluna gravada só em uma das operações |
| `CommonColumns` | Base com `DataInclusao`, `DataAlteracao`, `UsuarioInclusao`, `UsuarioAlteracao`, `Origem`, `TipoAutorInclusao` e `TipoAutorAlteracao` |
| `Basico` | `CommonColumns` mais `Auto` e `Descricao` |
| `IPOCOIndexes` | Índices declarados pela própria entidade |
| `Chave`, `Operador`, `Tipo` | Condição de um `WHERE` |
| `DBConfig` | Dados de conexão (SQLite e MySQL) |
| `ControleAlteracao` | Quem está alterando |

A chave usa o `[Key]` do próprio .NET (`System.ComponentModel.DataAnnotations`).

### Autor da alteração

```csharp
ControleAlteracao.Usuario = "servico";                        // vale para o programa todo

using (ControleAlteracao.Escopo(7, "maria", "tela de pedidos", TipoAutor.Local))
{
    // só nesta cadeia de chamadas, inclusive assíncronas; ao sair, volta o anterior
}
```

### Tipo de cada propriedade

`Conversores.PropriedadeTipo(PropertyInfo)`, também para as versões anuláveis:

| Tipo .NET | `Tipo` |
|---|---|
| `string` e qualquer outro não listado | `STRING` |
| `int`, `long` | `INT` |
| `decimal` | `MONEY` |
| `double` | `DOUBLE` |
| `DateTime`, `DateOnly` | `DATA` |
| `TimeSpan`, `TimeOnly` | `HORA` |
| `bool` | `BOOL` |
| `Guid` | `GUID` |
| `byte[]` | `BLOB` |
| `enum` | `ENUM` |

---

## Eventos: `EventBaseClass`

Base para classes que avisam o que estão fazendo. `Message`, `Error`, `Rows` e `Progresso` são **protegidos**: chama-se de dentro da classe derivada.

```csharp
public class Importador : EventBaseClass
{
    public void Executar() => Message("começou");
}

var i = new Importador();
i.MessageEvent += (texto, origem, linha, arquivo) => Console.WriteLine(texto);
i.ExceptionEvent += (erro, origem, linha, arquivo) => Console.WriteLine(erro);
```

Eventos: `MessageEvent`, `ErroEvent` (texto), `ExceptionEvent` (exceção), `ProgressMax` e `ProgressValue`. Tudo vai também para o log. `SetLogger` troca o destino, e vale para todas as instâncias.

---

## Log

```csharp
Logger.Path = @"C:\Logs";          // sem isso, .\Logs na pasta corrente
Logger.File = "MeuPrograma.log";   // grava em MeuPrograma_20261228.log; sem isso, usa o nome da máquina

var log = LoggerYordi.LoggerInstance();
log.Write(LogLevel.Warning, "algo suspeito");
log.Write(LogLevel.Error, "falhou", excecao);

var tipado = LoggerYordi.Instance<MinhaClasse>();   // também é ILogger<MinhaClasse>
```

- `Write` descobre método e linha em tempo de compilação. Prefira-o a `ILogger.Log`, que os procura em tempo de execução.
- `Logger.LogSync` e `Logger.LogAsync` gravam direto no arquivo.
- As mensagens também saem por `Trace`. Para vê-las na janela Saída do Visual Studio, registre um `DefaultTraceListener`.

---

## Arquivos e JSON

| Peça | Para quê |
|---|---|
| `FileTools` | Ler, escrever, listar, mover e excluir; `ConfigFolder`, `BDFolder` e `AppFolder` |
| `FileRepository<T>` | Um objeto em um arquivo JSON: `Salvar`, `Ler`, `LerAsync` |
| `obj.ToJson()`, `Conversores.FromJson<T>(texto)` | JSON em uma linha |

---

## Outras peças

| Peça | Para quê |
|---|---|
| `Conversores` | `ToInt`, `ToDecimal`, `ToBool`, `ToDataHora`, `SubstituiDiacritico`... Texto inválido vira o valor padrão, sem erro |
| `EnumExtensions` | `valor.GetDescription()` e `EnumExtensions.ToDisplay<T>()` para ComboBox |
| `ValidaObjetos` | CPF, CNPJ, e-mail, telefone, MAC, IP e URL |
| `NewGuid` | `NewSequentialGuid()`, na ordem do banco escolhido em `NewGuid.TipoGuid` |
| `DataPadrao` | `Brasilia`, `Maquina` e `MinValue` (01/01/1900) |
| `Rede` | IP externo, MAC, adaptadores e melhor IP para publicar um serviço |
| `Cripto` | `Encrypt` e `Decrypt` com senha. Leia as limitações antes de usar |

---

## Limitações conhecidas

Conferidas na 1.0.23:

- **`FileTools.ReadAllText(arquivo)`**, sem codificação, perde as quebras de linha e pode trocar a ordem do texto. Use `ReadAllText(arquivo, Encoding.UTF8)`. `ReadAllTextAsync` acrescenta uma quebra no final.
- **`Conversores.ToDecimal`** segue a cultura da máquina: em Windows em português, `"1.5"` vira `15`.
- **`Conversores.FromJson`** devolve `null` quando o texto é inválido, sem lançar erro. `FileRepository.Ler` faz o mesmo: arquivo estragado parece vazio.
- **`RemoveCaracteresEspeciais`** devolve o texto como recebeu.
- **`Cripto`** usa chave e vetor fixos, sem verificar alteração: o mesmo texto gera sempre o mesmo resultado. Serve para não deixar uma senha à vista, não para proteger dado sensível.
- **`ValidaObjetos.IsCNPJ`** não aceita o CNPJ alfanumérico. **`IsEmail`** recusa endereços com menos de 8 caracteres.
- **`DataPadrao.Brasilia`** devolve UTC, sem avisar, se o fuso não for encontrado na máquina.

---

## Changelog

### v1.0.23 (atual)
- **`ControleAlteracao` com escopo por cadeia de chamada (`AsyncLocal`)**: adicionada a API `Escopo(...)` para isolar autoria por requisição/fluxo assíncrono, evitando contaminação entre chamadas concorrentes.
- **Compatibilidade preservada**: getters e setters de `ControleAlteracao` continuam públicos e com fallback global fora de escopo.
- **Tipagem de autor em `CommonColumns`**: adicionadas colunas anuláveis `TipoAutorInclusao` e `TipoAutorAlteracao`.
- **Novo enum `TipoAutor`**: classificação do autor em `Local`, `NuvemPessoa` e `Aplicacao`.

### v1.0.22
- **Logger — serialização thread-safe via `Channel<T>`**: corrigido bug de mistura de entradas no arquivo de log quando múltiplas threads escreviam simultaneamente. Toda escrita (tanto `GraveSync` quanto `GraveAsync`) passa agora por um `Channel<string>` com consumidor único em background, eliminando interleaving de linhas sem bloquear as threads chamadoras.
- **`MontaNomeArquivoCompleto` thread-safe**: acesso ao nome do arquivo de log protegido por `lock` via método `ObterNomeArquivoCompleto()`, evitando condição de corrida na resolução do caminho entre threads concorrentes.

### v1.0.21
- **Logger — saída via `Trace`**: substituído `Debug.Write`/`Debug.WriteLine`/`Debug.Fail` por `Trace.*` e removida a guarda `if (Debugger.IsAttached)`. As mensagens agora são emitidas em builds Debug **e** Release, sem serem suprimidas pelo compilador ao publicar o pacote NuGet. Projetos consumidores devem registrar um `TraceListener` (ex.: `DefaultTraceListener`) para visualizar as mensagens.

### v1.0.20
- **`Conversores.PropriedadeTipo`**: adicionado suporte a `TimeOnly` e `TimeOnly?` (→ `Tipo.HORA`) e `DateOnly` e `DateOnly?` (→ `Tipo.DATA`).

### v1.0.19
- **Logger — método `Write()`**: captura automática de origem (método, linha, arquivo) via `[CallerMemberName]`/`[CallerLineNumber]`/`[CallerFilePath]` sem custo de reflection.
- **Logger tipado `LoggerYordi<T>`**: implementa `ILogger<T>`; singleton por tipo; categoria prefixada automaticamente na origem (`NomeClasse.NomeMetodo`); obtido via `LoggerYordi.Instance<T>()`.
- **Timestamp com milissegundos**: formato `dd/MM/yyyy HH:mm:ss.fff` em todas as mensagens.
- **Stack trace resumido**: exceções registradas exibem apenas `NomeArquivo.cs:line N` em vez do caminho completo, tanto no arquivo quanto no console/depurador.
- **Correção `[:0]`**: suprimido o bloco `[origem:linha]` quando origem e linha estão vazios/zero.
- **`ILogger.Log<TState>()` com origem via `StackFrame`**: quando chamado pelo framework ou via interface, a origem é capturada em runtime.

### v1.0.18.4
- Ajustes incrementais e estabilização da linha 1.0.18.
- Mensagens de log publicadas no console/debug para visibilidade imediata, além do arquivo.

### v1.0.18
- Adição: `UsarSQLiteWALMode` em `DBConfig`.
- Adição: novos recursos de identificação/classificação de IPs e adaptadores em `Rede`.

### v1.0.17
- Correção: excesso de nova linha ao escrever logs em console/debug.

### v1.0.16
- **Breaking change** no logging:
  - `LogAsync(Exception, ...)` → `Task<string?>`
  - `LogAsync(string, ...)` → `Task<string?>`
  - `LogSync(Exception, ...)` → `string?`
  - `LogSync(string, ...)` → `string?`

### v1.0.14
- Adição: `IPOCOIndexes`, `IPOCOIndexes.IndexInfo`, `Chave`.

### v1.0.11
- Correção em `Conversores.FromJson` com `AssemblyQualifiedName` string.

### v1.0.10
- Correção na classe `Cripto` (reuso de instância/chave).
- Inclusão do projeto console para testes.

### v1.0.9
- Adição de `FileRepository<T>`.

---

## Licença

MIT. Autor: Leopoldo Yordi ([@leoyordi](https://github.com/leoyordi)).
