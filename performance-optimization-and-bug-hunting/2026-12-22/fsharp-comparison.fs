module P
open System
open System.Collections
open System.Collections.Generic
open Acolyte.Functional.Collections

exception Boom of string
/// A source that can fail at a chosen step and records what the reader does.
type Source<'T>(items: 'T[], failAt: int, failure: string) =
    let log = ResizeArray<string>()
    member _.Log = String.Join(" ", log)
    interface IEnumerable<'T> with
        member _.GetEnumerator() : IEnumerator<'T> =
            log.Add "open"
            if failure = "open" then raise (Boom "open")
            let mutable i = -1
            { new IEnumerator<'T> with
                member _.Current : 'T = (if failure = "current" && i = failAt then raise (Boom "current")); items[i]
              interface IEnumerator with
                member _.Current : obj = box items[i]
                member _.MoveNext() =
                    i <- i + 1
                    log.Add $"m{i}"
                    if failure = "move" && i = failAt then raise (Boom "move")
                    i < items.Length
                member _.Reset() = raise (NotSupportedException())
              interface IDisposable with
                member _.Dispose() =
                    log.Add "dispose"
                    if failure = "dispose" then raise (Boom "dispose") }
        member this.GetEnumerator() : IEnumerator = (this :> IEnumerable<'T>).GetEnumerator()

let run (f: seq<'T> -> 'R) (s: Source<'T>) =
    let r = try Choice1Of2 (f s) with e -> Choice2Of2 (e.GetType().Name + (match e with Boom m -> m | _ -> ""))
    r, s.Log
let rnd = Random 4300
let mutable cases = 0
let bits (x: float) = BitConverter.DoubleToInt64Bits x
let special = [| nan; -nan; infinity; -infinity; 0.0; -0.0; Double.MaxValue; 1.0; 1.0; 2.0 |]
let same name (a: 'R * string) (b: 'R * string) shown =
    cases <- cases + 1
    if a <> b then failwithf "DIFF %s\n ours %A\n std  %A\n in %A" name a b shown
for _ in 1..60000 do
    let n = rnd.Next(0, 8)
    let items = Array.init n (fun _ -> special[rnd.Next special.Length])
    let failure = [| ""; ""; "open"; "move"; "current"; "dispose" |][rnd.Next 6]
    let at = rnd.Next(0, 9)
    let cb = rnd.Next(0, 12)
    let mk () = Source(items, at, failure)
    let shown = (items, failure, at, cb)
    // A callback that fails at a chosen call.
    let key () =
        let mutable c = 0
        fun (x: float) -> (c <- c + 1; (if c = cb then raise (Boom "callback")); Math.Round(x / 2.0))
    let red () =
        let mutable c = 0
        fun (a: float) (b: float) -> (c <- c + 1; (if c = cb then raise (Boom "callback")); a - b * 2.0)
    let cmp (name: string) (ours: seq<float> -> float option) (std: seq<float> -> float) =
        // The JIT chooses the operand order of an addition, so the sign of a computed NaN is not fixed.
        let bits (x: float) = if Double.IsNaN x && not (String.IsNullOrEmpty name) && name[0] <> 'm' then 0x7FF8000000000000L else bits x
        let a = run (ours >> Option.map bits) (mk ())
        if n = 0 && failure <> "open" && not (failure = "move" && at = 0) && failure <> "dispose" then
            cases <- cases + 1
            if a <> (Choice1Of2 None, "open m0 dispose") then failwithf "DIFF empty %s %A" name a
        elif n > 0 || failure <> "dispose" then same name a (run (std >> bits >> Some) (mk ())) shown
    cmp "min" SeqEx.tryMin Seq.min
    cmp "max" SeqEx.tryMax Seq.max
    cmp "minBy" (fun s -> SeqEx.tryMinBy (key ()) s) (fun s -> Seq.minBy (key ()) s)
    cmp "maxBy" (fun s -> SeqEx.tryMaxBy (key ()) s) (fun s -> Seq.maxBy (key ()) s)
    cmp "average" SeqEx.tryAverage Seq.average
    cmp "averageBy" (fun s -> SeqEx.tryAverageBy (key ()) s) (fun s -> Seq.averageBy (key ()) s)
    cmp "reduce" (fun s -> SeqEx.tryReduce (red ()) s) (fun s -> Seq.reduce (red ()) s)
    // skipSafe against Seq.skip, which reads and fails in the same way when the source is long enough.
    let count = rnd.Next(-1, 10)
    let read = rnd.Next(1, 9)
    let take (s: seq<float>) = s |> Seq.truncate read |> Seq.map bits |> Seq.toList
    if count <= n then same "skip" (run (SeqEx.skipSafe count >> take) (mk ())) (run (Seq.skip count >> take) (mk ())) (shown, count, read)
    elif failure = "" then
        cases <- cases + 1
        let r, log = run (SeqEx.skipSafe count >> take) (mk ())
        if r <> Choice1Of2 [] || log <> "open " + String.Join(" ", [ for i in 0..n -> $"m{i}" ]) + " dispose" then failwithf "DIFF short %A" (r, log)
    let ints = Array.init n id
    let expected = ints |> Array.filter (fun i -> i >= count)
    if ArrayEx.skipSafe count ints <> expected || ListEx.skipSafe count (List.ofArray ints) <> List.ofArray expected then failwith "DIFF list or array"
    if ArrayEx.appendSingleton 99 ints <> Array.append ints [| 99 |] || ListEx.appendSingleton 99 (List.ofArray ints) <> List.ofArray ints @ [ 99 ] then failwith "DIFF append"
printfn "OK %d cases" cases
