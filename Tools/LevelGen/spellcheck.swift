// Checks words against the macOS spell checker (NSSpellChecker), which has real
// dictionaries with inflected forms for languages like Russian.
// Usage: spellcheck <language code>   (reads one word per line from stdin)
// Prints "1 word" if the word is spelled correctly, "0 word" otherwise.
// prepare_wordlists.py compiles this automatically when run with --spellcheck.
import AppKit

let language = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "en"
let checker = NSSpellChecker.shared
guard checker.setLanguage(language) else {
    FileHandle.standardError.write("macOS has no spelling dictionary for '\(language)'\n".data(using: .utf8)!)
    exit(1)
}
while let line = readLine() {
    let word = line.trimmingCharacters(in: .whitespaces)
    if word.isEmpty { continue }
    let miss = checker.checkSpelling(of: word, startingAt: 0, language: language, wrap: false,
                                     inSpellDocumentWithTag: 0, wordCount: nil)
    print(miss.location == NSNotFound ? "1 \(word)" : "0 \(word)")
}
