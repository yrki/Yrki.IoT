import { setWorkerUrl } from 'maplibre-gl';
// MapLibre looks for its worker next to its own module, where a bundled build has no such file.
// Let Vite bundle the worker and point MapLibre at the emitted asset.
import workerUrl from 'maplibre-gl/dist/maplibre-gl-worker.mjs?worker&url';

setWorkerUrl(workerUrl);
