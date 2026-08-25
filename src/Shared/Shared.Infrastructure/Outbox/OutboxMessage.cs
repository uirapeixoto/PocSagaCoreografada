namespace Shared.Infrastructure.Outbox;

/// <summary>
/// Implementa o padrão Outbox Pattern para garantir entrega confiável de eventos Kafka.
///
/// Fluxo transacional (ACID garantido):
/// 1. Command handler atualiza o estado da agregação NO MESMO banco de dados
/// 2. Command handler enfileira OutboxMessage via OutboxRepositoryExtensions.Enqueue()
/// 3. Ambas as operações ocorrem na MESMA transação - sucesso de ambas ou falha de ambas
/// 4. OutboxPublisherService (BackgroundService) periodicamente:
///    - Consulta registros com PublishedAt == null (não publicados)
///    - Publica para Kafka usando PartitionKey (garante ordem por saga)
///    - Atualiza PublishedAt após confirmação Kafka (acks=all)
/// 5. Processadores (Consumers) idempotentes: EventId evita duplicação se Kafka entregar 2x
///
/// Benefícios:
/// - Transacionalidade: eventos não são perdidos mesmo se o serviço cair pós-negócio pré-publicação
/// - Ordem garantida: PartitionKey agrupa todos os eventos de uma ordem no mesmo Kafka partition
/// - Idempotência: EventId permite que consumers processem a mesma mensagem sem efeitos duplicados
/// - Rastreabilidade: CreatedAt, PublishedAt, AttemptCount, LastError para observabilidade
/// </summary>
public sealed class OutboxMessage
{
    /// <summary>Identificador único do registro de outbox (auditoria/dedupação no banco).</summary>
    public Guid Id { get; init; }

    /// <summary>Identificador do evento (usado por consumers para idempotência - rejeita EventId duplicados).</summary>
    public Guid EventId { get; init; }

    /// <summary>Tópico Kafka destino (e.g., "order-events", "payment-events").</summary>
    public required string Topic { get; init; }

    /// <summary>Tipo do evento (e.g., "OrderCreated", "PaymentApproved") - discriminador para desserialização.</summary>
    public required string EventType { get; init; }

    /// <summary>Partition key Kafka (always orderId) - garante que TODOS eventos da mesma saga fiquem no mesmo partition e ordenados.</summary>
    public required string PartitionKey { get; init; }

    /// <summary>Payload JSON pré-serializado contendo EventEnvelope&lt;TPayload&gt; - evita serialização dupla.</summary>
    public required string Payload { get; init; }

    /// <summary>Timestamp de criação do registro - marca quando o evento foi gerado (tempo de negócio).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Timestamp de publicação no Kafka (null enquanto aguarda envio) - OutboxPublisherService atualiza após acks=all.</summary>
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>Contador de tentativas de publicação - rastreia retries em caso de falhas transientes.</summary>
    public int AttemptCount { get; set; }

    /// <summary>Mensagem de erro da última tentativa de publicação - para debugging de falhas persistentes.</summary>
    public string? LastError { get; set; }

    public static OutboxMessage Create(
        Guid eventId,
        string topic,
        string eventType,
        string partitionKey,
        string payloadJson) =>
        new()
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            Topic = topic,
            EventType = eventType,
            PartitionKey = partitionKey,
            Payload = payloadJson,
            CreatedAt = DateTimeOffset.UtcNow
        };
}
