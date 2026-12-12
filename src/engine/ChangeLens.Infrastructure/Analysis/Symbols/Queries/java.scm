(class_declaration name: (identifier) @symbol.name) @symbol.type
(interface_declaration name: (identifier) @symbol.name) @symbol.interface
(enum_declaration name: (identifier) @symbol.name) @symbol.type
(record_declaration name: (identifier) @symbol.name) @symbol.type
(record_declaration parameters: (formal_parameters (formal_parameter name: (identifier) @symbol.name) @symbol.field))
(annotation_type_declaration name: (identifier) @symbol.name) @symbol.interface
(annotation_type_element_declaration name: (identifier) @symbol.name) @symbol.method
(method_declaration name: (identifier) @symbol.name) @symbol.method
(constructor_declaration name: (identifier) @symbol.name) @symbol.method
(compact_constructor_declaration name: (identifier) @symbol.name) @symbol.method
(field_declaration declarator: (variable_declarator name: (identifier) @symbol.name)) @symbol.field
(constant_declaration declarator: (variable_declarator name: (identifier) @symbol.name)) @symbol.constant
(enum_constant name: (identifier) @symbol.name) @symbol.constant
(package_declaration [(identifier) (scoped_identifier)] @symbol.name) @symbol.module
(method_declaration
  (modifiers [(marker_annotation name: (_) @test.attribute) (annotation name: (_) @test.attribute)])
  name: (identifier) @test.name) @test.declaration
(import_declaration [(identifier) (scoped_identifier)] @reference.import @reference.import_source)
(method_invocation name: (identifier) @reference.call)
(object_creation_expression type: [(type_identifier) (scoped_type_identifier)] @reference.call)
(identifier) @reference.identifier
(type_identifier) @reference.identifier
