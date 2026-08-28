# Elendheim Cipher

A desktop translator for Elendian, a constructed writing system where English is
rewritten in hangul letters, with symbols standing in for common letter pairs,
whole words, and repeated letters.

Type in either box and the other one keeps up as you go.

## The cipher

Every letter has its own Elendian form, upper and lower case, and on top of that
a set of rules fires before the letters are swapped:

- **Whole words** get their own symbol, so `I`, `yes`, `no` and `you` are never
  picked apart into letters.
- **Letter pairs and clusters** collapse into one symbol each, longest first:
  `th` becomes `£`, `ing` becomes `=`, `ou` becomes `«`, and so on.
- **Position matters** for `s` and `e` at the end of a word.
- **Doubled letters** are written once, followed by `全` to mark the repeat, so
  `LL` becomes `L全`.
- **Digits** swap for greek letters.

The order those rules run in is the whole trick, since an earlier rule takes its
letters before a later one can claim them. **Show Rules** in the app lays out
every rule in the order it is applied, along with why the awkward ones sit where
they do. **Show Alphabet** lists the letter-for-letter swaps.

## Getting it

Two downloads on the [latest release](https://github.com/HenryElendheim/Elendheim-Cipher/releases),
take whichever suits you:

- **`ElendheimCipherSetup.exe`** — the installer. Adds a Start Menu entry, an
  optional desktop shortcut, and an uninstaller under Add or remove programs.
  Installs for the current user only, so it never asks for admin rights.
- **`ElendheimCipher.exe`** — the portable version. One file, run it from
  anywhere, installs nothing.

Either way there is no .NET runtime to install, it is all self-contained.

Windows may warn about an unrecognised app on first launch, since neither file
is code-signed. Choose **More info -> Run anyway**.

## Building from source

Needs the .NET 10 SDK.

```
dotnet publish ElendheimCipher/ElendheimCipher.csproj -c Release -o publish
```

That produces the single-file `publish/ElendheimCipher.exe`.

To build the installer as well you need [Inno Setup 6](https://jrsoftware.org/isinfo.php),
then run the publish above and:

```
ISCC.exe installer/ElendheimCipher.iss
```

Both artifacts land in `dist/`.

## Notes

Decoding is not quite lossless in two places, by design:

- Apostrophes all collapse to `%`, so the original kind is not recorded.
- The pair and cluster symbols do not carry case, so `The` comes back as `the`.

## License

MIT, see [LICENSE](LICENSE).
