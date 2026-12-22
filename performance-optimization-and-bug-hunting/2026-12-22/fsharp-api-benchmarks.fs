namespace Acolyte.Study

open System
open System.Threading.Tasks
open Acolyte.Functional.Collections
open Acolyte.Functional.Core
open BenchmarkDotNet.Attributes
open BenchmarkDotNet.Running

/// The source is lazy. The check before the standard call therefore starts it twice.
[<MemoryDiagnoser>]
type AggregateBenchmarks() =
    let mutable source: seq<float> = Seq.empty

    [<Params(16, 1024)>]
    member val Count = 0 with get, set

    [<GlobalSetup>]
    member this.Setup() =
        let items = Array.init this.Count (fun i -> float (i * 7919 % 1009))
        source <- Seq.filter (fun _ -> true) items
        if this.TryMax() <> Some(Array.max items) || this.CheckThenMax() <> this.TryMax() || this.Max() <> Array.max items then failwith "max"
        if this.TryAverage() <> Some(Array.average items) || this.Average() <> Array.average items then failwith "average"
        if this.TryMinBy() <> Some(Array.minBy abs items) || this.MinBy() <> Array.minBy abs items then failwith "minBy"

    [<Benchmark>]
    member _.Max() = Seq.max source

    [<Benchmark>]
    member _.CheckThenMax() = if Seq.isEmpty source then None else Some(Seq.max source)

    [<Benchmark>]
    member _.TryMax() = SeqEx.tryMax source

    [<Benchmark>]
    member _.MinBy() = Seq.minBy abs source

    [<Benchmark>]
    member _.TryMinBy() = SeqEx.tryMinBy abs source

    [<Benchmark>]
    member _.Average() = Seq.average source

    [<Benchmark>]
    member _.TryAverage() = SeqEx.tryAverage source

[<MemoryDiagnoser>]
type TaskBenchmarks() =
    let some = Some 1
    let none: int option = None
    let ready (x: int) = Task.FromResult(x + 1)
    let pending (x: int) = task {
        do! Task.Yield()
        return x + 1
    }
    let viaAsync (f: int -> Task<int>) x =
        x |> Option.mapAsync (fun v -> async { return! f v |> Async.AwaitTask }) |> Async.StartImmediateAsTask
    let byHand (f: int -> Task<int>) (x: int option) = task {
        match x with
        | Some v ->
            let! r = f v
            return Some r
        | None -> return None
    }

    [<GlobalSetup>]
    member this.Setup() =
        let all = [ this.HandReady(); this.MapTaskReady(); this.AsyncReady(); this.HandPending(); this.MapTaskPending(); this.AsyncPending() ]
        if all |> List.exists (fun t -> t.Result <> Some 2) || (this.MapTaskNone()).Result.IsSome || (this.AsyncNone()).Result.IsSome then failwith "task"

    [<Benchmark>]
    member _.HandReady() : Task<int option> = byHand ready some

    [<Benchmark>]
    member _.MapTaskReady() : Task<int option> = Option.mapTask ready some

    [<Benchmark>]
    member _.AsyncReady() : Task<int option> = viaAsync ready some

    [<Benchmark>]
    member _.HandPending() : Task<int option> = byHand pending some

    [<Benchmark>]
    member _.MapTaskPending() : Task<int option> = Option.mapTask pending some

    [<Benchmark>]
    member _.AsyncPending() : Task<int option> = viaAsync pending some

    [<Benchmark>]
    member _.MapTaskNone() : Task<int option> = Option.mapTask ready none

    [<Benchmark>]
    member _.AsyncNone() : Task<int option> = viaAsync ready none

module Program =
    [<EntryPoint>]
    let main args =
        BenchmarkSwitcher.FromAssembly(typeof<TaskBenchmarks>.Assembly).Run(args) |> ignore
        0
