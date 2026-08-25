namespace Stock.Domain.Aggregates;
/// <summary>
/// Item reservado do estoque
/// Um SKU (unidade de manutenção de estoque) é utilizado para identificar e rastrear produtos. 
/// Os varejistas dependem de SKUs de produto para recuperar compras do estoque, organizar mercadorias e classificar itens por fatores como preço, cor e tamanho. 
/// Em outras palavras, os SKUs ajudam a simplificar a operação. 
/// </summary>
public sealed class ReservedItem
{
    public Guid Id { get; private init; }
    public Guid ReservationId { get; private init; }
    public string Sku { get; private init; } = default!;
    public int Quantity { get; private init; }

    private ReservedItem() { }

    internal static ReservedItem Create(Guid reservationId, string sku, int quantity) =>
        new()
        {
            Id = Guid.NewGuid(),
            ReservationId = reservationId,
            Sku = sku,
            Quantity = quantity
        };
}
/*
O que é SKU de produto?
Uma unidade de manutenção de estoque (SKU) é um código escaneável que os varejistas usam para identificar e rastrear um produto. 
Os varejistas que utilizam SKUs de produto atribuem um código exclusivo a cada item em seu software de gestão de estoque.

Os SKUs são alfanuméricos, tendem a ter de oito a 10 caracteres e contêm sequências de caracteres que representam 
diferentes características do produto, como preço, fabricante, cor e tamanho. 
Essas informações são codificadas nos SKUs de produto em ordem de importância, de modo que as informações mais úteis aparecem primeiro.

Ao contrário de outros códigos de produto, os SKUs são criados pelas próprias empresas. 
Eles podem ser personalizados para atender às necessidades de fornecedores e clientes e para rastreamento preciso de estoque.

Como cada varejista cria seu próprio conjunto de SKUs, um mesmo item do mesmo fabricante, vendido por lojas diferentes, pode ter SKUs diferentes em cada operação.


Usando um sistema SKU, é possível ter controle da disponibilidade de estoque de um determinado produto e todas as suas variações. Grupo Soma
Por que os SKUs são importantes para seu negócio?
Um sistema de SKUs bem estruturado facilita a identificação dos produtos em todas as etapas da operação. 
Com códigos padronizados, a equipe localiza itens mais rapidamente, separa pedidos com menos erros e reduz o tempo gasto procurando produtos no estoque. 
Além disso, os SKUs ajudam a identificar itens com baixa saída, produtos duplicados e falhas nos processos de recebimento e conferência, contribuindo 
para uma gestão mais eficiente.

Imagine uma loja de bicicletas de bairro, onde cada tipo de câmara de ar possui um SKU exclusivo. Ao registrar uma venda no sistema de ponto de venda (PDV), 
o preço correto é aplicado automaticamente e a quantidade disponível no estoque é atualizada. 
Ao mesmo tempo, o código permite acompanhar quais modelos têm maior demanda, facilitando o planejamento da reposição antes que os produtos acabem.

Esse controle mais preciso também gera impactos financeiros. 
Quando a empresa sabe exatamente quais produtos vendem mais e quais permanecem parados no estoque, consegue evitar compras desnecessárias, 
reduzir perdas e manter níveis de estoque mais equilibrados. 
Como resultado, há menos risco de ruptura ou excesso de mercadorias, melhor aproveitamento do capital de giro e uma experiência de compra mais 
consistente para o cliente.
*/
