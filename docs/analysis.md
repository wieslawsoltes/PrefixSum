**Algorithm Insights**
- Vello’s core docs call out prefix-scans as the way it moves classic sequential graphics work onto massively parallel hardware, avoiding intermediate buffers (`vello/src/lib.rs:15`).
- The rendering pipeline generalizes prefix-sum as monoids: `Monoid::combine` defines the associative operation (`vello_encoding/src/monoid.rs:6`), and `PathMonoid` packs path bookkeeping into reductions over 32‑bit tag words (`vello_encoding/src/path.rs:334`).
- GPU execution does a hierarchical reduce/scan sequence: `pathtag_reduce` compresses tag blocks inside a workgroup (`vello_shaders/shader/pathtag_reduce.wgsl:28`), `pathtag_reduce2` handles second-level reduction for very large scenes (`vello_shaders/shader/pathtag_reduce2.wgsl:27`), and `pathtag_scan` combines per-block partials with the reduced parents to write exclusive prefix sums back to memory (`vello_shaders/shader/pathtag_scan.wgsl:51`). Dispatch orchestration in Rust allocates the intermediate buffers and swaps in the large-scene variant when necessary (`vello/src/render.rs:204`).
- CPU fallbacks reuse the same monoid logic, iterating per workgroup-sized chunk while threading a running prefix (`vello_shaders/src/cpu/pathtag_scan.rs:17`).
- Draw object processing mirrors the pattern: `draw_reduce` builds per-workgroup monoid aggregates of draw tags (`vello_shaders/shader/draw_reduce.wgsl:37`), and `draw_leaf` stores the exclusive prefix for each draw item while consuming the offsets to gather gradients, clips, and image payloads (`vello_shaders/src/cpu/draw_leaf.rs:36`).
- The fine rasterizer keeps applying prefix-sum thinking. Workgroup memory stores winding deltas that are expanded with inclusive scans across rows and pixels, and per-batch work allocation relies on a scan over segment hit counts to balance threads before the binary search handoff (`vello_shaders/shader/fine.wgsl:94`, `vello_shaders/shader/fine.wgsl:197`).

**Sparse Strips Pipeline**
- The hybrid “sparse strips” path is a CPU-first rewrite that still leans on SIMD and streaming accumulation. `StripGenerator` flattens geometry, tiles it, sorts the tiles, then emits strips via the shared renderer (`sparse_strips/vello_common/src/strip_generator.rs:80`).
- `Tiles::make_tiles` bins every line segment into 4×4 tiles, encoding winding contributions and clamping to viewport bounds while keeping data structure layout friendly for vector sorting (`sparse_strips/vello_common/src/tile.rs:240`).
- `strip::render` walks the sorted tiles once, maintaining `winding_delta` and per-column accumulators to produce row-wise strips and contiguous alpha spans; the `dispatch!` macro swaps in the best SIMD width at runtime (`sparse_strips/vello_common/src/strip.rs:101`, `sparse_strips/vello_common/src/strip.rs:119`, `sparse_strips/vello_common/src/strip.rs:268`, `sparse_strips/vello_common/src/strip.rs:408`).
- Because strips expose dense spans only where coverage is non-zero, the approach pairs naturally with sparsity-aware caches or tiled GPUs, and it can feed either a CPU blitter or a fragment shader-based pipeline.

**Practical Takeaways**
- Prefix-sum-based monoids give you deterministic offsets for command streams, allowing GPU kernels to jump straight to their payloads without serial preprocessing. The same patterns make it easy to shard work across CPU threads while still emitting contiguous buffers.
- Sparse strips show how to rehearse GPU-style tiling on the CPU: pre-sort by tile, accumulate coverage forward-only, and compress into strip descriptors plus alpha masks. That reduces memory bandwidth and lets a second stage (CPU or GPU) composite efficiently.
- The current C# prototype follows the same architecture: tiled segment binning, strip accumulation, and prefix scans now drive a simple `VectorRenderer` that can paint into an RGBA pixmap. Analytic winding accumulation is in place, but tone/gamma alignment with SkiaSharp still needs work.

**C# .NET 8 Library Plan (Prefix Scan + Sparse Strips)**
1. [x] Establish monoid abstraction and SIMD prefix scans (`PrefixScan`, `PrefixScanFloat`).
2. [x] Provide span-based APIs and unsafe-friendly data access.
3. [x] Implement block-wide scan specials for Vector256/Vector512 with CPU feature detection toggles.
4. [x] Add segmented and streaming scan variants (inclusive/exclusive) with `IBufferWriter<T>` sinks.
5. [x] Introduce work-stealing scheduler for large scans (local prefix + global adjustment) and parallel tests.
6. [ ] Expose GPU hooks: design monoid descriptors that can emit WGSL/HLSL (defer execution).
7. [x] Port tiler (`Tile`, `Tiles`) with proper horizontal/vertical handling.
8. [x] Implement strip emission and coverage accumulation mirroring `strip::render` (tile-local winding area integration now replaces the temporary supersampling pass).
9. [x] Add `StripStorage` abstraction with replace/append modes and pooled buffers.
10. [ ] Wire parallel strip generation (row/segment partitioning) with deterministic merges.
11. [x] Build initial validation harness (SVG fixtures -> pixmaps, golden images).
12. [x] Author BenchmarkDotNet suites comparing scalar vs SIMD vs parallel for scans and strip generation.
13. [ ] Ensure cross-platform coverage (ARM64 AdvSIMD vs x64 AVX) with fallback baselines and document perf deltas.

**Vector 2D Rendering API Outline**
1. [x] Provide `Pixmap` target and `VectorRenderer.Render(RenderFrame)` skeleton.
2. [x] Offer direct `RenderToPixmap` and strip prefix offsets (current MVP).
3. [x] Add `Canvas` recorder with immediate-mode commands (FillPath, StrokePath, DrawImage).
4. [x] Introduce `PathBuilder`, `StrokeStyle`, and `Paint` primitives referencing existing geometry/peniko types (PathBuilder implemented; StrokeStyle/Paint pending).
5. [x] Build command buffer (`DrawTagBuffer`, payload streams) and reuse prefix scans to compute offsets (initial command buffer introduced; expand for full payloads).
6. [x] Hook tiler/strip generator into recorded commands, enabling multiple paths per frame.
7. [x] Implement CPU compositor that consumes strips, expands alpha masks, and blends with SIMD spans.
8. [ ] Design GPU backend blueprint (record resources, generate WGSL kernels, schedule compute passes).
9. [ ] Add resource pooling (`RenderOptions`) for buffer reuse, strip storage, and multi-thread scheduling knobs.
10. [ ] Flesh out API ergonomics: layers (`SaveLayer/Restore`), transforms, image uploads, gradients.

**Latest Implementation Progress**
- [x] Vectorized block scans now cover AVX2 and AVX-512 lanes, and the parallel scheduler selects the resolved backend instead of re-detecting per chunk.
- [x] Supersample coverage rides on a shared `TileCoverageSampler` with benches for 4×4 vs 8×8 sampling, plus a per-path tile cache to avoid recomputing tiles that reuse the same geometry.
- [x] Stroke flattening emits rounded caps/joins via analytic arcs so simple stroke draws mirror SkiaSharp defaults far more closely.
- [x] Strip generation threads the Vello-style winding delta to gate fill-gap spans; SVG goldens were regenerated and a star regression now asserts a richer fractional coverage palette.
- [x] Tile coverage carry now drives gap filling directly, restoring solid interior fills and cutting the Skia RMSE gap to ~58 (down from ~135) on the star stress test.
- [x] Stroke row-carry is suppressed and sRGB-aware blending landed, reducing false winding spans and lowering RMSE to ~34 while matching Skia’s tone curve more closely.

**Next Steps**
1. [x] Replace the temporary line/column intersection mask with true winding-area accumulation per tile (SIMD-friendly) so coverage matches Vello’s fractional AA model.
2. [x] Expand the SVG fixture suite (curves, joins, fill winding) and promote the validation harness to produce golden pixmaps for regression testing.
3. [ ] Re-run the prefix-scan benchmarks on an x86_64 machine with AVX2/AVX-512 to capture SIMD vs scalar deltas (`dotnet run -c Release --project benchmarks/PrefixSumBenchmarks/PrefixSumBenchmarks.csproj`) and record the Auto vs Scalar gap for both int32 and float32 scans.
4. [ ] Profile the analytic compositor against SkiaSharp (RMSE now ~34) and continue tuning sRGB-aware blending or gamma remap to close the remaining tone gap.
5. [ ] Fix residual stroke-cap overshoot (row16 near x≈12) by refining cap flattening / clipping so Skia’s horizontal stroke footprint is matched exactly.
