(class_definition name: (identifier) @symbol.name) @symbol.type
(function_definition name: (identifier) @symbol.name) @symbol.function
(function_definition name: (identifier) @test.name) @test.declaration
(class_definition name: (identifier) @test.class_name) @test.class
(import_statement name: (dotted_name) @reference.import)
(import_from_statement name: (dotted_name) @reference.import)
(import_from_statement module_name: (dotted_name) @reference.import)
(call function: (identifier) @reference.call)
(call function: (attribute attribute: (identifier) @reference.call))
(identifier) @reference.identifier
