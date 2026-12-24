# Changelog

English: [CHANGELOG.md](CHANGELOG.md)

## 1.0.9

Esta versão corrige uma falha ao retomar extrações no Android e pequenos ajustes de interface introduzidos na 1.0.8.

### Corrigido

- **Android:** retomar a extração de um único PKG com "Retomar e verificar arquivos existentes" falhava com `KeyNotFoundException` ao gravar arquivos pendentes em subpastas já existentes.
- **Android:** pressionar Voltar com o diálogo de confirmação de update avulso aberto minimizava o app em vez de fechar o diálogo.
- **Configurações:** as barras de comparação de 5 GB e 20 GB em **Como funciona a extração** ficavam com largura zero em idiomas que usam vírgula como separador decimal (incluindo português, espanhol, francês, alemão, italiano, russo, turco e indonésio).
- **Registro de extrações:** extrações com falha total (`Falha na extração`) agora entram na contagem dos cartões de resumo.
- **Notificações no Android:** o temporizador de progresso em segundo plano agora é interrompido antes da notificação final de conclusão, cancelamento ou erro.

## 1.0.8

Esta versão corrige a extração lenta no Android.

### Corrigido

- **Android:** extrair um único PKG para uma pasta escolhida pelo seletor do sistema era extremamente lento em jogos grandes e podia parecer travado em 1%, porque a pasta ficava mais lenta de consultar a cada arquivo gravado. Os arquivos agora são gravados direto pela API de armazenamento do Android, com uma única listagem da pasta em vez de uma consulta por arquivo. O God of War III Remastered (47 GB, 6.241 arquivos) é extraído em cerca de 21 minutos num Xiaomi POCO X6 Pro.
- **Android:** a CPU é mantida acordada durante a extração, então ela continua com a tela apagada ou com o app em segundo plano.
- **Android:** a notificação de progresso continua atualizando com o app em segundo plano, toca o som de notificação ao terminar a extração e avisa que extrações em segundo plano são um pouco mais lentas.
- Novo cartão **Como funciona a extração** em Configurações, com uma comparação de tamanho e tempo.

## 1.0.7

A leitura e a extração dos pacotes não mudaram. Esta versão traz uma interface nova, um instalador novo para o Windows e 12 idiomas. No Android, extrair vários PKGs de uma vez para uma pasta escolhida pelo seletor do sistema ficou bem mais rápido.

### Novo

- **Medidor de desempenho:** CPU, memória e disco usados pelo OrbisExtract durante a extração, com gráfico dos últimos 60 segundos.
- **12 idiomas na interface:** inglês, português, espanhol, francês, alemão, italiano, russo, japonês, chinês (simplificado), coreano, turco e indonésio. "Automático" segue o idioma do sistema.
- **Tela de registro de extrações** e **tela de configurações** (idioma, tema, Sobre), no lugar das janelas suspensas.
- **Tema Noite**, mais escuro que o padrão.
- **Novo visual do instalador do Windows,** com a marca do OrbisExtract, tema escuro e os 12 idiomas. Atualiza no lugar e leva o .NET junto.

### Mudou

- Novo visual: fonte Familjen Grotesk, ícones de traço fino, espaçamento mais enxuto, painel de log redesenhado e animações curtas.
- A janela abre ajustada à tela na primeira vez.
- Download menor no Windows: de 201 MB para 99 MB, e o instalador tem cerca de 33 MB (eram 51 MB).

### Corrigido

- **Android:** extrair vários PKGs de uma vez para uma pasta escolhida pelo seletor do sistema não fica mais lento conforme a pasta enche. O God of War III Remastered (47 GB, 6.262 arquivos) é extraído em cerca de 21 minutos num Xiaomi POCO X6 Pro.
- Os botões de minimizar, maximizar e fechar não respondiam quando o clique era na borda de cima.

