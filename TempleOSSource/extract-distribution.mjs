// Port of TempleOS Kernel/Compress.HC ArcEntryGet / ArcExpandBuf.
// RedSea directory layout is Kernel/KernelA.HH CDirEntry (64-byte disk records).
import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {createHash} from 'node:crypto';

export function expand(input) {
    const size = Number(input.readBigUInt64LE(8));
    const type = input[16];
    if (type === 1) return input.subarray(17, 17 + size);
    if (type !== 2 && type !== 3) throw new Error('Unknown compression type ' + type);
    const minimum = type === 2 ? 128 : 256;
    const entries = Array.from({length:4096}, () => ({base:0, ch:0, next:-1}));
    const hash = new Int32Array(4096).fill(-1);
    let freeIndex = minimum, bits = type === 2 ? 8 : 9, limit = 1 << bits;
    let current = -1, next = -1;
    function entryGet() {
        current = next;
        if (bits < 12) {
            next = freeIndex++;
            if (freeIndex === limit) { bits++; limit = 1 << bits; }
        } else {
            do { if (++freeIndex === limit) freeIndex = minimum; } while (hash[freeIndex] !== -1);
            next = freeIndex;
            const entry = entries[next];
            let prev = -1, index = hash[entry.base];
            while (index !== -1 && index !== next) { prev = index; index = entries[index].next; }
            if (index !== -1) {
                if (prev < 0) hash[entry.base] = entry.next;
                else entries[prev].next = entry.next;
            }
        }
    }
    entryGet();
    let bit = 17 * 8;
    function read() {
        let value = 0;
        for (let i = 0; i < bits; i++, bit++) value |= ((input[bit >> 3] >> (bit & 7)) & 1) << i;
        return value;
    }
    const output = Buffer.alloc(size);
    let pos = 0, last = read(), lastCh = last;
    output[pos++] = last;
    entryGet();
    while (pos < size) {
        const base = read();
        const stack = [];
        let code = base;
        if (current === base) { stack.push(lastCh); code = last; }
        while (code >= minimum) {
            stack.push(entries[code].ch);
            code = entries[code].base;
            if (stack.length > 4096) throw new Error('Invalid compression dictionary');
        }
        stack.push(code);
        lastCh = code;
        const entry = entries[current];
        entry.base = last;
        entry.ch = lastCh;
        entry.next = hash[last];
        hash[last] = current;
        entryGet();
        while (stack.length && pos < size) output[pos++] = stack.pop();
        last = base;
    }
    return output;
}

export async function extract(isoPath, destination) {
    const iso = await readFile(isoPath);
    const expected = '2facf5d7cfa08de4c47aede4a64cfb44';
    if (createHash('md5').update(iso).digest('hex') !== expected)
        throw new Error('TempleOS.ISO does not match the publisher MD5');
    await mkdir(destination, {recursive:true});
    const manifest = [];
    for (const name of ['BlackDiamond','FlapBat','BomberGolf','Varoom','CastleFrankenstein']) {
        const marker = Buffer.from(name + '.HC.Z\0');
        const offset = iso.indexOf(marker);
        if (offset < 0 || iso.indexOf(marker, offset + 1) >= 0) throw new Error('Ambiguous directory entry ' + name);
        const entry = offset - 2;
        const cluster = Number(iso.readBigUInt64LE(entry + 40));
        const size = Number(iso.readBigUInt64LE(entry + 48));
        const compressed = iso.subarray(cluster * 512, cluster * 512 + size);
        if (Number(compressed.readBigUInt64LE(0)) !== size) throw new Error('Bad archive size ' + name);
        const output = expand(compressed);
        await writeFile(destination + '/' + name + '.HC', output);
        const terminator = output.indexOf(0);
        await writeFile(destination + '/' + name + '.source.txt', output.subarray(0, terminator).toString('latin1'));
        manifest.push({name, cluster, compressedBytes:size, bytes:output.length,
            sha256:createHash('sha256').update(output).digest('hex')});
    }
    await writeFile(destination + '/distribution-manifest.json', JSON.stringify({
        source:'https://templeos.org/Downloads/TempleOS.ISO', md5:expected, games:manifest
    }, null, 2));
    return manifest;
}
