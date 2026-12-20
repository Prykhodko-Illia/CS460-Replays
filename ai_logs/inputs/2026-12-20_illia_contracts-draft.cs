



record ReplayMetadata(
    seed
    difficulty
    gameId
);

record ReplayCommand(
    int Seq
    Type
    JsonPayload
    hash
)

record CommandBatch(
    int fromSeq
    IReadOnlyList<ReplayCommand> commands
)


enum ReplayErrorCode
{
    NotFound
    conflict
    gap
    invalidbatch
    unavialable
}

enum conflicttype
{
    gap,
    mismatch
    overlap    
}

record ReplayError
{
    ReplayErrorCode code
    message
    int expectedFromSeq
    int lastSeq
    int conflictSeq
    conflicttype conflict
}

record AppendResult(
    bool ok
    bool isduplicate
    int lastSeq
    ReplayError? error
)
record CompleteResult(
    bool ok
    int FinalSeq
    ReplayError? error
)

record ReplayCompletion(
    int FinalSeq
    finalstatejson
    finalstatehash
)

interface IReplayStore
{
    Task<StoreResult<ReplayId>> CreateAsync(ReplayMetadata metadata);
    Task<AppendResult> AppendAsync(ReplayId id, CommandBatch batch);
    Task<CompleteResult> CompleteAsync(ReplayId id, ReplayCompletion completion);
    Task<StoreResult<ReplayDocument>> GetAsync(ReplayId id); 
}

record StoreResult<T>(
    bool ok
    T? Value
    ReplayError? Error
)