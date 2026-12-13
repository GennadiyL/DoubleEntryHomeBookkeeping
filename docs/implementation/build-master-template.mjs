// Run with Node.js 24 before packaging Master. Only schema and root groups belong here.
import { DatabaseSync } from 'node:sqlite';
import { mkdirSync, readFileSync, renameSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { randomUUID } from 'node:crypto';

const backend = new URL('../../backend/', import.meta.url);
const assets = new URL('Master.Impl/Assets/', backend);
mkdirSync(assets, { recursive: true });
const staging = new URL(randomUUID() + '.tmp', assets);
try {
  const db = new DatabaseSync(fileURLToPath(staging));
  try {
    for (const name of ['001-schema.sql', '002-initial-data.sql']) {
      db.exec(readFileSync(new URL('DataAccess.EntityFramework.SqLite/Assets/' + name, backend), 'utf8'));
    }
    if (db.prepare('PRAGMA integrity_check').get().integrity_check !== 'ok' ||
        db.prepare('PRAGMA foreign_key_check').get()) {
      throw new Error('Invalid Master template');
    }
  } finally {
    db.close();
  }
  renameSync(staging, new URL('master-template.db', assets));
} finally {
  rmSync(staging, { force: true });
}
