(package (full_ident) @symbol.name) @symbol.module
(service (service_name (identifier) @symbol.name)) @symbol.interface
(service (rpc (rpc_name (identifier) @symbol.name)) @symbol.method)
(message (message_name (identifier) @symbol.name)) @symbol.type
(enum (enum_name (identifier) @symbol.name)) @symbol.type

(import path: (string) @reference.import)
(message_or_enum_type (identifier) @reference.identifier .)
