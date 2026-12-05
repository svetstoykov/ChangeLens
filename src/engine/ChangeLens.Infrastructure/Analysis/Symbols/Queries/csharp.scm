(class_declaration name: (identifier) @symbol.name) @symbol.type
(struct_declaration name: (identifier) @symbol.name) @symbol.type
(record_declaration name: (identifier) @symbol.name) @symbol.type
(enum_declaration name: (identifier) @symbol.name) @symbol.type
(interface_declaration name: (identifier) @symbol.name) @symbol.interface
(namespace_declaration name: (identifier) @symbol.name) @symbol.module
(file_scoped_namespace_declaration name: (identifier) @symbol.name) @symbol.module
(method_declaration name: (identifier) @symbol.name) @symbol.method
(constructor_declaration name: (identifier) @symbol.name) @symbol.method
(property_declaration name: (identifier) @symbol.name) @symbol.property
(field_declaration (variable_declaration (variable_declarator name: (identifier) @symbol.name))) @symbol.field
(method_declaration (attribute_list (attribute) @test.attribute) name: (identifier) @test.name) @test.declaration
(using_directive) @reference.import
(invocation_expression function: (identifier) @reference.call)
(invocation_expression function: (member_access_expression expression: (identifier) @reference.container name: (identifier) @reference.call))
(object_creation_expression type: (identifier) @reference.call)
(identifier) @reference.identifier
