using Sporim.Application.Abstractions.Messaging;

namespace Sporim.Application.Features.Proofs.Queries.GetPublicProof;

public sealed record GetPublicProofQuery(string ShortCode) : IQuery<PublicProofReadModel>;
