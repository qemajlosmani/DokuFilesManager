import { Injectable } from '@angular/core';

const KEY_NAME = 'dokuStorageKey';

/**
 * Keeps the session values in localStorage in an unreadable form.
 *
 * The key is random, created in each browser and stored next to the data. That
 * hides the values from a casual look, but it is not a protection against
 * someone who can run code in this browser. No key is shipped with the app.
 */
@Injectable({ providedIn: 'root' })
export class CryptoStorageService {
  private readonly storageKey = this.loadOrCreateKey();

  private encoder = new TextEncoder();
  private decoder = new TextDecoder();

  private loadOrCreateKey(): string {
    const existing = localStorage.getItem(KEY_NAME);
    if (existing && existing.length >= 32) return existing;

    const bytes = crypto.getRandomValues(new Uint8Array(32));
    const key = Array.from(bytes, b => b.toString(16).padStart(2, '0')).join('');
    localStorage.setItem(KEY_NAME, key);
    return key;
  }

  async setEncrypted(key: string, value: string): Promise<void> {
    if (window.isSecureContext) {
      const payloadB64 = await this.encryptToPayload(value);
      localStorage.setItem(key, 's:' + payloadB64);
    } else {
      const obfuscated = this.xorObfuscate(value);
      localStorage.setItem(key, 'o:' + obfuscated);
    }
  }

  async getDecrypted(key: string): Promise<string | null> {
    const raw = localStorage.getItem(key);
    if (!raw) return null;

    if (raw.startsWith('s:')) {
      return await this.decryptFromPayload(raw.slice(2));
    } else if (raw.startsWith('o:')) {
      return this.xorDeobfuscate(raw.slice(2));
    }

    // Written by an older version with another key: treat as "nothing stored".
    return null;
  }

  remove(key: string): void {
    localStorage.removeItem(key);
  }

  // ========================================================================
  // SECURE CONTEXT — AES-GCM via crypto.subtle
  // ========================================================================

  private async encryptToPayload(plain: string): Promise<string> {
    const salt = crypto.getRandomValues(new Uint8Array(16));
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const key = await this.deriveKey(salt);

    const cipherBuf = await crypto.subtle.encrypt(
      { name: 'AES-GCM', iv },
      key,
      this.encoder.encode(plain)
    );

    const cipher = new Uint8Array(cipherBuf);
    const version = 1;
    const saltLen = salt.length;
    const ivLen = iv.length;
    const header = new Uint8Array(1 + 2 + 2);
    header[0] = version;
    header[1] = (saltLen >> 8) & 0xff;
    header[2] = saltLen & 0xff;
    header[3] = (ivLen >> 8) & 0xff;
    header[4] = ivLen & 0xff;

    const packed = this.concatMany(header, salt, iv, cipher);
    return this.toBase64(packed);
  }

  private async decryptFromPayload(payloadB64: string): Promise<string | null> {
    try {
      const packed = this.fromBase64(payloadB64);
      if (packed.length < 5) return null;

      const version = packed[0];
      if (version !== 1) return null;

      const saltLen = (packed[1] << 8) | packed[2];
      const ivLen = (packed[3] << 8) | packed[4];
      const offsetSalt = 5;
      const offsetIv = offsetSalt + saltLen;
      const offsetCipher = offsetIv + ivLen;

      if (packed.length < offsetCipher) return null;

      const salt = packed.slice(offsetSalt, offsetSalt + saltLen);
      const iv = packed.slice(offsetIv, offsetIv + ivLen);
      const cipher = packed.slice(offsetCipher);
      const key = await this.deriveKey(salt);

      const plainBuf = await crypto.subtle.decrypt(
        { name: 'AES-GCM', iv },
        key,
        cipher
      );

      return this.decoder.decode(plainBuf);
    } catch {
      return null;
    }
  }

  private async deriveKey(salt: Uint8Array): Promise<CryptoKey> {
    const saltBuf = salt.buffer.slice(salt.byteOffset, salt.byteOffset + salt.byteLength);

    const baseKey = await crypto.subtle.importKey(
      'raw',
      this.encoder.encode(this.storageKey),
      { name: 'PBKDF2' },
      false,
      ['deriveKey']
    );

    return crypto.subtle.deriveKey(
      {
        name: 'PBKDF2',
        salt: saltBuf as ArrayBuffer,
        iterations: 100_000,
        hash: 'SHA-256',
      },
      baseKey,
      { name: 'AES-GCM', length: 256 },
      false,
      ['encrypt', 'decrypt']
    );
  }

  // ========================================================================
  // INSECURE CONTEXT — XOR obfuscation fallback (HTTP only)
  // ========================================================================

  private xorObfuscate(value: string): string {
    return this.toBase64(this.xor(this.encoder.encode(value)));
  }

  private xorDeobfuscate(b64: string): string | null {
    try {
      return this.decoder.decode(this.xor(this.fromBase64(b64)));
    } catch {
      return null;
    }
  }

  private xor(bytes: Uint8Array): Uint8Array {
    const key = this.encoder.encode(this.storageKey);
    return bytes.map((b, i) => b ^ key[i % key.length]);
  }

  // ========================================================================
  // UTILS
  // ========================================================================

  private concatMany(...chunks: Uint8Array[]): Uint8Array {
    const total = chunks.reduce((sum, c) => sum + c.length, 0);
    const out = new Uint8Array(total);
    let offset = 0;
    for (const c of chunks) {
      out.set(c, offset);
      offset += c.length;
    }
    return out;
  }

  private toBase64(arr: Uint8Array): string {
    let binary = '';
    for (let i = 0; i < arr.length; i++) binary += String.fromCharCode(arr[i]);
    return btoa(binary);
  }

  private fromBase64(b64: string): Uint8Array {
    const binary = atob(b64);
    const bytes = new Uint8Array(binary.length);
    for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
    return bytes;
  }
}