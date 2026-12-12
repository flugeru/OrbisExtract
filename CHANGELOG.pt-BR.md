# Changelog

English: [CHANGELOG.md](CHANGELOG.md)

## 1.0.7

A leitura e a extração dos pacotes não mudaram nesta versão. Esta versão trata da interface, do instalador e dos idiomas.

### Novo

- **Medidor de desempenho** na tela inicial. Durante a extração ele mostra a CPU, a memória, a leitura e a gravação de disco usadas pelo próprio OrbisExtract, com gráfico dos últimos 60 segundos e média, pico e total. Pausar para a contagem. Uma linha de resumo entra no log e no histórico de extrações.
- **12 idiomas na interface:** inglês, português, espanhol, francês, alemão, italiano, russo, japonês, chinês (simplificado), coreano, turco e indonésio. "Automático" segue o idioma do sistema e usa inglês quando o idioma não é suportado. As notas de versão exibidas no app seguem a mesma regra.
- **Tela de registro de extrações**, no lugar da janela suspensa. Um cartão por extração com resultado, data, duração, quantidade de arquivos e tamanho, relatório que expande, contadores no topo, botão "Limpar registro" com confirmação em dois toques e um estado vazio.
- **Tela de configurações**, no lugar das janelas de idioma e Sobre. Reúne o idioma, o tema e o bloco Sobre (versão, links do repositório e do autor, verificação de atualização e resumo da licença). O Esc volta.
- **Tema Noite**, mais escuro que o padrão. Os temas trocam na hora, em Configurações, e ficam salvos.
- **Instalador do Windows refeito em Rust**, no lugar do Inno Setup. Instala só para o usuário atual, sem pedir administrador, leva o .NET junto para não ser preciso instalar mais nada, pode criar atalho na área de trabalho, inclui desinstalador e fala os mesmos 12 idiomas, escolhidos pelo idioma do Windows. Se houver uma instalação antiga feita pelo Inno Setup, a nova é instalada ao lado e a antiga não é mexida.

### Mudou

- **Fonte:** Familjen Grotesk em todas as plataformas, no lugar da Inter.
- **Ícones:** novos ícones de traço fino para registro, configurações, voltar, confirmação, aviso, excluir e links. Os botões de ícone perderam o contorno e ganharam um destaque redondo ao passar o mouse ou pressionar.
- **Espaçamento:** margens, botões, cantos arredondados e títulos menores, para a tela ficar menos pesada. O Android mantém os alvos de toque maiores.
- **Botões** com estados claros de hover, pressionado e desativado.
- **Painel de log:** linhas compactas em fonte monoespaçada com hora, nível colorido e texto selecionável, sobre um fundo mais escuro e com a coluna do monitor mais larga.
- **Movimento:** animações curtas de entrada para telas e cartões, e uma barra de progresso que desliza em vez de pular. Tudo é dispensado quando o Windows está com os efeitos de animação desligados.
- **Primeira abertura:** a janela abre do tamanho da tela e centralizada. Se a tela for pequena demais, abre maximizada.
- **Barra de título** com o ícone do app ao lado do nome.
- **Downloads menores:** a versão do Windows caiu de 201 MB para 99 MB sem símbolos de depuração e sem recursos de idioma que não são usados, e o instalador tem cerca de 30 MB (eram 51 MB).

### Corrigido

- Os botões de minimizar, maximizar e fechar não respondiam quando o clique era na borda de cima. A área de redimensionar da janela ficava por cima deles.

### Removido

- O script do Inno Setup e o gerador de imagem do assistente.
- O pacote da fonte Inter.
