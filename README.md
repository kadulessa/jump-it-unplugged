# Jump IT Unplugged

Mais tempo fora da tomada no **Lenovo LOQ 15IAX9E (83ME)**.

![Ícone](assets/icon.png)

## O que faz

- **Desliga a RTX 3050 na bateria.** No modo híbrido automático, o notebook deveria desconectar a placa ao sair da tomada. Às vezes o serviço `NVDisplay.ContainerLocalSystem`, da NVIDIA, a consulta sem parar e impede isso. Se a RTX continuar ligada 40 segundos depois de tirar o cabo, o programa para esse serviço, espera a placa desconectar e religa o serviço.
- **Apaga a luz do teclado junto com a tela** e acende de novo quando a tela volta (mínimo ou máximo, à escolha).

No notebook em que foi criado, o gasto caiu de cerca de 30 W para 12 a 18 W em uso leve.

## Instalar

1. Execute `JumpIT-Unplugged-Setup.exe` e aceite o pedido de administrador. O instalador não tem assinatura digital, então o Windows pode mostrar um aviso do SmartScreen.
2. No Lenovo Vantage, deixe o modo híbrido da GPU no **automático**.

O programa inicia com o Windows e fica perto do relógio. Clique com o botão direito no ícone para ver se a RTX está ligada, o gasto e as opções. Para remover, use Aplicativos instalados, do Windows.

## Quando ele não mexe na RTX

- Na tomada.
- Com monitor externo ligado.
- Com algum programa usando mais de 200 MB da placa.
- Fora do modo híbrido automático.

São no máximo 3 tentativas cada vez que o cabo é retirado.

## Limitações

- Só instala no modelo 83ME.
- O notebook não informa o brilho atual do teclado. Por isso a luz volta no nível escolhido no menu, mesmo que estivesse desligada antes.
- No modo Silencioso (Fn+Q), o próprio notebook mantém o teclado apagado.

## Gerar

`powershell -ExecutionPolicy Bypass -File build.ps1` (precisa do Inno Setup 6). O resultado fica em `dist`.