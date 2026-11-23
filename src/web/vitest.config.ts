import { defineConfig } from 'vitest/config';

// Angular supplies compilation and TestBed setup. Bound worker memory on developer workstations and CI.
export default defineConfig({ test: { maxWorkers: 2, pool: 'forks' } });
