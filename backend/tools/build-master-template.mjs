import { strictEqual } from 'node:assert';
import { DatabaseSync } from 'node:sqlite';
import { mkdirSync, readFileSync, renameSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { randomUUID } from 'node:crypto';

const backend = new URL('../', import.meta.url);
const scripts = new URL('DataAccess.EntityFramework.SqLite/Assets/', backend);
build(new URL('Master.Impl/Assets/dehb-template.db', backend));
if (process.argv.includes('--test')) {
  // Check the matching Master fixture without shipping a second test database.
  populate(':memory:', '003-master-test-data.sql');
  build(new URL('dehb.db', scripts), '004-local-test-data.sql');
}

function build(target, seed) {
  const assets = new URL('./', target);
  mkdirSync(assets, { recursive: true });
  const staging = new URL(randomUUID() + '.tmp', assets);
  try {
    populate(fileURLToPath(staging), seed);
    renameSync(staging, target);
  } finally {
    rmSync(staging, { force: true });
  }
}

function populate(path, seed) {
  const db = new DatabaseSync(path);
  try {
    for (const name of ['001-schema.sql', '002-initial-data.sql', seed].filter(Boolean)) {
      db.exec(readFileSync(new URL(name, scripts), 'utf8'));
    }
    const count = table => db.prepare('SELECT count(*) AS n FROM "' + table + '"').get().n;
    strictEqual(count('SystemConfig'), seed ? 1 : 0);
    strictEqual(count('LocalConfig'), seed === '004-local-test-data.sql' ? 1 : 0);
    strictEqual(count('LocalRegistration'), seed === '003-master-test-data.sql' ? 1 : 0);
    strictEqual(count('Transaction'), seed ? 500 : 0);
    strictEqual(count('LocalJson'), 0);
    strictEqual(count('LocalSyncBatch'), 0);
    strictEqual(db.prepare('PRAGMA integrity_check').get().integrity_check, 'ok');
    strictEqual(db.prepare('PRAGMA foreign_key_check').get(), undefined);
  } finally {
    db.close();
  }
}
