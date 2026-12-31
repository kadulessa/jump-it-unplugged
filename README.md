# Jump IT Unplugged

Mais bateria no **Lenovo LOQ 15IAX9E (83ME)**: desliga a RTX 3050 ao sair da tomada e apaga a luz do teclado junto com a tela.

🌐 Português · [English below](#english)

<img src="assets/icon.png" width="128" alt="Jump IT Unplugged">

> **Só para o modelo 83ME.** O instalador não continua em outros notebooks.

## Como baixar

1. Abra a [página da versão mais recente](https://github.com/kadulessa/jump-it-unplugged/releases/latest).
2. Em **Assets**, baixe **JumpIT-Unplugged-Setup.exe**, execute e aceite o pedido de administrador. O assistente deixa escolher a pasta e os atalhos.

Se o Windows mostrar **"O Windows protegeu o computador"** (o arquivo não tem assinatura digital), clique em **Mais informações** e em **Executar assim mesmo**.

O programa inicia com o Windows e fica perto do relógio. Clique no ícone para ver a situação da RTX, o gasto e as opções. Para remover, use **Configurações > Aplicativos** ou o atalho **Desinstalar** do Menu Iniciar. Para mudar de pasta, desinstale e instale de novo.

**Atualizações:** quando houver versão nova, o programa avisa. Clique no ícone e em **Atualizar para a versão X**; ele baixa, confere e instala sozinho.

## O que ele faz

- **Desliga a RTX 3050 na bateria.** No modo híbrido automático, o notebook deveria desconectar a placa ao sair da tomada. Às vezes o serviço `NVDisplay.ContainerLocalSystem`, da NVIDIA, a consulta sem parar e impede isso. Se a RTX continuar ligada depois de 25 segundos, o programa para o serviço, espera a placa desconectar e religa o serviço.
- **Fecha a verificação de hardware do Lenovo Vantage quando ela está parada.** Aberta em segundo plano, ela também segura a RTX. Se houver um teste em andamento, o programa espera.
- **Na bateria, apaga a luz do teclado junto com a tela.**
- **Segue o Windows:** o menu acompanha o tema claro ou escuro e a cor de destaque.

No notebook em que foi criado, o gasto caiu de cerca de 30 W para 12 a 18 W em uso leve. O seu resultado pode ser diferente.

## Quando ele não mexe na RTX

- Na tomada.
- Com monitor externo ligado.
- Com algum programa usando mais de 200 MB da placa.
- Fora do modo híbrido automático.
- Com a verificação de hardware do Vantage em andamento.

São no máximo 3 tentativas cada vez que o cabo é retirado.

## Limitações

- **Na tomada, o teclado continua aceso.** O notebook ignora todos os comandos testados.
- **No modo Silencioso (Fn+Q), a luz só volta com Fn+Espaço.** Para apagar o teclado, o programa entra nesse modo quando a tela apaga e devolve o modo anterior quando ela volta. Nos outros modos, ele tenta acender de novo no nível escolhido no menu.
- O menu está só em português.

## Privacidade

O programa não coleta dados. Ele só acessa a internet para consultar e baixar versões novas aqui no GitHub, ao abrir e a cada 6 horas. As opções e o registro ficam no seu computador.

Dúvidas ou problemas: [abra uma solicitação aqui](https://github.com/kadulessa/jump-it-unplugged/issues).

## Para desenvolvedores

`powershell -ExecutionPolicy Bypass -File build.ps1` gera o programa e o instalador em `dist`. Precisa do [Inno Setup 6](https://jrsoftware.org/isinfo.php); o compilador de C# já vem com o Windows.

Para publicar uma versão, mude o arquivo `VERSION`, crie um release com a tag `vX.Y.Z` e anexe `JumpIT-Unplugged-Setup.exe`, com esse nome.

---

## English

More battery life on the **Lenovo LOQ 15IAX9E (83ME)**: turns off the RTX 3050 when you unplug the charger and turns off the keyboard light along with the screen.

> **83ME model only.** The installer stops on any other laptop. The app menu is in Portuguese only.

**Download:** open the [latest release](https://github.com/kadulessa/jump-it-unplugged/releases/latest), get **JumpIT-Unplugged-Setup.exe**, run it and accept the administrator prompt. The setup wizard (in Portuguese) lets you choose the folder and shortcuts. If Windows shows "Windows protected your PC" (the file isn't digitally signed), click **More info** > **Run anyway**. The app starts with Windows and stays near the clock. Uninstall from **Settings > Apps**.

**Updates:** when a new version is out, the app notifies you. Click its icon and then **Atualizar para a versão X** (Update to version X); it downloads, verifies and installs it.

**What it does**

- **Turns off the RTX 3050 on battery.** In automatic hybrid mode the laptop should disconnect the GPU when unplugged, but NVIDIA's `NVDisplay.ContainerLocalSystem` service sometimes keeps polling it. If the GPU is still on after 25 seconds, the app stops the service, waits for the GPU to disconnect and starts the service again.
- **Closes Lenovo Vantage's hardware scan when it is idle,** since it can also keep the GPU on.
- **On battery, turns off the keyboard light along with the screen.**
- **Follows Windows:** the menu uses your light or dark theme and accent color.

On the laptop it was made for, power draw dropped from about 30 W to 12–18 W in light use. Your results may vary.

**It leaves the GPU alone** when plugged in, with an external monitor connected, when a program is using more than 200 MB of GPU memory, outside automatic hybrid mode, or while a Vantage hardware scan is running.

**Limitations:** when plugged in, the keyboard light stays on, because the laptop ignores every command tested. In Quiet mode (Fn+Q), the light only comes back with Fn+Space.

**Privacy:** the app collects no data. It only goes online to check for and download new versions here on GitHub, at startup and every 6 hours. Questions or problems: [open an issue](https://github.com/kadulessa/jump-it-unplugged/issues).

---

**Aplicativo independente e gratuito**, sem vínculo com a Lenovo, a NVIDIA ou a Microsoft. As marcas citadas pertencem aos seus donos. Use por sua conta e risco.

**Free, independent app**, not affiliated with Lenovo, NVIDIA or Microsoft. All trademarks belong to their owners. Use at your own risk.

Feito por / Made by [Kadu Lessa](https://kadulessa.com.br) · [Jump IT](https://jumpit.com.br) · [Jump IT Promoções](https://promo.jumpit.com.br)
