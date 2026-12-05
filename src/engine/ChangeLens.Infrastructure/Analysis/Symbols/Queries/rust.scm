(struct_item name: (type_identifier) @symbol.name) @symbol.type
(enum_item name: (type_identifier) @symbol.name) @symbol.type
(union_item name: (type_identifier) @symbol.name) @symbol.type
(trait_item name: (type_identifier) @symbol.name) @symbol.interface
(mod_item name: (identifier) @symbol.name) @symbol.module
(function_item name: (identifier) @symbol.name) @symbol.function
(function_signature_item name: (identifier) @symbol.name) @symbol.method
(field_declaration name: (field_identifier) @symbol.name) @symbol.field
(const_item name: (identifier) @symbol.name) @symbol.constant
(static_item name: (identifier) @symbol.name) @symbol.constant
(function_item name: (identifier) @test.name) @test.declaration
(use_declaration argument: (_) @reference.import)
(call_expression function: (identifier) @reference.call)
(call_expression function: (scoped_identifier name: (identifier) @reference.call))
(struct_expression name: (type_identifier) @reference.call)
(identifier) @reference.identifier
(type_identifier) @reference.identifier
(field_identifier) @reference.identifier
